using System.Text;
using SimplePstViewer.Models;
using XstReader;
using XstReader.ElementProperties;

namespace SimplePstViewer.Services;

/// <summary>
/// Wraps XstReader. The PST is read through a single file stream, so every access
/// goes through one lock and runs on a background thread to keep the UI responsive.
/// </summary>
public sealed class PstService : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private XstFile? _file;

    public string? FilePath { get; private set; }
    public bool IsOpen => _file != null;

    public async Task<T> RunAsync<T>(Func<T> work)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try { return await Task.Run(work).ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    public Task RunAsync(Action work) => RunAsync<bool>(() => { work(); return true; });

    /// <summary>Opens a PST/OST and returns the root node of the folder tree.</summary>
    public Task<FolderNode> OpenAsync(string path) => RunAsync(() =>
    {
        CloseCore();
        var file = new XstFile(path);
        try
        {
            var rootFolder = file.RootFolder;
            var root = new FolderNode(Path.GetFileNameWithoutExtension(path), null, 0, 0, isRoot: true) { IsExpanded = true };

            // PSTs keep the real folders under "Top of Personal Folders" / "Top of Outlook data file";
            // OSTs keep them under "IPM_SUBTREE". Skip the internal folders above them.
            var top = FindTopFolder(rootFolder, 3) ?? rootFolder;

            foreach (var child in SafeFolders(top))
                root.Children.Add(BuildNode(child));

            _file = file;
            FilePath = path;
            return root;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    });

    public Task CloseAsync() => RunAsync(CloseCore);

    private void CloseCore()
    {
        _file?.Dispose();
        _file = null;
        FilePath = null;
    }

    private static FolderNode BuildNode(XstFolder folder)
    {
        int total = 0, unread = 0;
        try { total = folder.ContentCount; unread = folder.ContentUnreadCount; } catch { /* damaged counts */ }

        var node = new FolderNode(string.IsNullOrWhiteSpace(folder.DisplayName) ? "(unnamed folder)" : folder.DisplayName,
                                  folder, total, unread);
        foreach (var child in SafeFolders(folder))
            node.Children.Add(BuildNode(child));
        return node;
    }

    private static XstFolder? FindTopFolder(XstFolder folder, int depth)
    {
        var children = SafeFolders(folder).ToList();
        var hit = children.FirstOrDefault(f =>
        {
            var n = f.DisplayName ?? "";
            return n.StartsWith("Top of", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("IPM_SUBTREE", StringComparison.OrdinalIgnoreCase);
        });
        if (hit != null || depth <= 1) return hit;
        foreach (var c in children)
        {
            var found = FindTopFolder(c, depth - 1);
            if (found != null) return found;
        }
        return null;
    }

    private static IEnumerable<XstFolder> SafeFolders(XstFolder folder)
    {
        try { return folder.Folders.ToList(); }
        catch { return Array.Empty<XstFolder>(); }
    }

    /// <summary>Reads the header fields of every message in a folder, newest first.</summary>
    public Task<List<MessageItem>> LoadMessagesAsync(XstFolder folder) => RunAsync(() =>
    {
        var list = new List<MessageItem>();
        IEnumerable<XstMessage> messages;
        try { messages = folder.Messages.ToList(); }
        catch { return list; }

        foreach (var m in messages)
        {
            try
            {
                var date = ToLocal(m.Date ?? m.ReceivedTime ?? m.SubmittedTime);
                var fromAddress = GetString(m, PropertyCanonicalName.PidTagSenderSmtpAddress)
                                  ?? GetString(m, PropertyCanonicalName.PidTagSentRepresentingSmtpAddress)
                                  ?? GetString(m, PropertyCanonicalName.PidTagSenderEmailAddress)
                                  ?? "";
                if (!fromAddress.Contains('@')) fromAddress = ""; // skip Exchange "/O=..." DN addresses

                bool high = false;
                try { high = m.Importance?.ToString() is "High" or "2"; } catch { }

                list.Add(new MessageItem(m, m.From ?? "", fromAddress, m.To ?? "", m.Subject ?? "", date,
                                         m.IsRead, SafeHasVisibleAttachments(m), high));
            }
            catch
            {
                // Skip messages that are too damaged to read.
            }
        }

        list.Sort((a, b) => Nullable.Compare(b.Date, a.Date));
        return list;
    });

    /// <summary>Reads the body, recipients and attachments of one message.</summary>
    public Task<MessageContent> LoadContentAsync(MessageItem item) => RunAsync(() =>
    {
        var m = item.Message;
        var format = BodyFormat.None;
        string text = "";
        try
        {
            var body = m.Body;
            if (body != null)
            {
                format = body.Format switch
                {
                    XstMessageBodyFormat.Html => BodyFormat.Html,
                    XstMessageBodyFormat.Rtf => BodyFormat.Rtf,
                    XstMessageBodyFormat.PlainText => BodyFormat.PlainText,
                    _ => BodyFormat.PlainText,
                };
                text = body.Text ?? "";
                if (string.IsNullOrEmpty(text) && body.Bytes is { Length: > 0 } bytes)
                    text = format == BodyFormat.Rtf ? Encoding.Latin1.GetString(bytes) : Encoding.UTF8.GetString(bytes);
            }
        }
        catch (Exception ex)
        {
            format = BodyFormat.PlainText;
            text = $"[This message body could not be read: {ex.Message}]";
        }

        var content = new MessageContent
        {
            Item = item,
            To = Safe(() => m.To),
            Cc = Safe(() => m.Cc),
            Format = format,
            BodyText = text,
        };

        List<XstAttachment> attachments;
        try { attachments = m.Attachments.ToList(); }
        catch { attachments = new(); }

        foreach (var a in attachments)
        {
            try
            {
                var contentId = (a.ContentId ?? "").Trim().Trim('<', '>');
                bool isInlineImage = !string.IsNullOrEmpty(contentId) && a.IsFile;

                if (isInlineImage && format == BodyFormat.Html &&
                    text.Contains("cid:" + contentId, StringComparison.OrdinalIgnoreCase))
                {
                    using var ms = new MemoryStream();
                    a.SaveToStream(ms);
                    content.InlineResources[contentId] = new InlineResource(ms.ToArray(), MimeFor(a.FileName ?? a.LongFileName ?? ""));
                    continue; // shown in the body, not as a chip
                }

                if (a.IsHidden && !a.IsEmail) continue;

                var name = a.LongFileName;
                if (string.IsNullOrWhiteSpace(name)) name = a.FileName;
                if (string.IsNullOrWhiteSpace(name)) name = a.DisplayName;
                if (string.IsNullOrWhiteSpace(name)) name = a.IsEmail ? "Attached message" : "attachment";
                if (a.IsEmail && !Path.HasExtension(name)) name += ".msg";

                content.Attachments.Add(new AttachmentItem(a, name, a.Size, a.IsEmail));
            }
            catch
            {
                // ignore unreadable attachment
            }
        }

        return content;
    });

    /// <summary>Reads a short text preview for each item. Runs in small batches so clicks are not blocked.</summary>
    public async Task LoadPreviewsAsync(IReadOnlyList<MessageItem> items, CancellationToken token)
    {
        const int batch = 20;
        for (int i = 0; i < items.Count && !token.IsCancellationRequested; i += batch)
        {
            var slice = items.Skip(i).Take(batch).Where(x => !x.PreviewLoaded).ToList();
            if (slice.Count == 0) continue;

            var results = await RunAsync(() =>
            {
                var r = new List<(MessageItem, string)>();
                foreach (var item in slice)
                {
                    if (token.IsCancellationRequested || _file == null) break;
                    string preview = "";
                    try
                    {
                        var body = item.Message.Body;
                        if (body != null)
                        {
                            var text = body.Text ?? "";
                            preview = body.Format switch
                            {
                                XstMessageBodyFormat.Html => TextSnippets.FromHtml(text),
                                XstMessageBodyFormat.Rtf => TextSnippets.FromRtf(text),
                                _ => TextSnippets.FromPlain(text),
                            };
                        }
                        item.Message.ClearContents(); // release the cached body
                    }
                    catch { }
                    r.Add((item, preview));
                }
                return r;
            }).ConfigureAwait(true);

            foreach (var (item, preview) in results)
            {
                item.Preview = preview;
                item.PreviewLoaded = true;
            }
        }
    }

    public Task SaveAttachmentAsync(AttachmentItem attachment, string path) => RunAsync(() =>
    {
        using var fs = File.Create(path);
        attachment.Attachment.SaveToStream(fs);
    });

    private static bool SafeHasVisibleAttachments(XstMessage m)
    {
        // Cheap flag check; reading every attachment table here would make big folders slow.
        try { return m.HasAttachments; } catch { return false; }
    }

    private static string? GetString(XstMessage m, PropertyCanonicalName tag)
    {
        try
        {
            var s = m.PropertyValue(tag) as string;
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }
        catch { return null; }
    }

    private static string Safe(Func<string?> f)
    {
        try { return f() ?? ""; } catch { return ""; }
    }

    /// <summary>PST times are stored in UTC.</summary>
    private static DateTime? ToLocal(DateTime? d)
    {
        if (d is null) return null;
        var v = d.Value;
        return v.Kind == DateTimeKind.Local ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc).ToLocalTime();
    }

    public static string MimeFor(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        ".webp" => "image/webp",
        ".svg" => "image/svg+xml",
        ".tif" or ".tiff" => "image/tiff",
        ".ico" => "image/x-icon",
        _ => "image/jpeg",
    };

    public void Dispose()
    {
        CloseCore();
        _gate.Dispose();
    }
}
