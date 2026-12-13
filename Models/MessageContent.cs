using XstReader;

namespace SimplePstViewer.Models;

public enum BodyFormat { None, PlainText, Html, Rtf }

/// <summary>Everything needed to show one message in the reading pane.</summary>
public sealed class MessageContent
{
    public required MessageItem Item { get; init; }
    public string To { get; init; } = "";
    public string Cc { get; init; } = "";
    public BodyFormat Format { get; init; }
    public string BodyText { get; set; } = "";
    public List<AttachmentItem> Attachments { get; init; } = new();
    /// <summary>Inline images keyed by Content-ID (without angle brackets), lower-case.</summary>
    public Dictionary<string, InlineResource> InlineResources { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed record InlineResource(byte[] Data, string MimeType);

/// <summary>A visible (downloadable) attachment shown as a chip in the reading pane.</summary>
public sealed class AttachmentItem
{
    public AttachmentItem(XstAttachment attachment, string fileName, long size, bool isEmail)
    {
        Attachment = attachment;
        FileName = fileName;
        Size = size;
        IsEmail = isEmail;
    }

    public XstAttachment Attachment { get; }
    public string FileName { get; }
    public long Size { get; }
    public bool IsEmail { get; }

    public string SizeText => Size switch
    {
        <= 0 => "",
        < 1024 => $"{Size} B",
        < 1024 * 1024 => $"{Size / 1024.0:0.#} KB",
        _ => $"{Size / (1024.0 * 1024.0):0.#} MB",
    };

    public string Glyph
    {
        get
        {
            if (IsEmail) return "";
            var ext = Path.GetExtension(FileName).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".tif" or ".tiff" or ".webp" or ".heic" => "", // Photo
                ".zip" or ".7z" or ".rar" or ".gz" => "",   // Package
                ".mp3" or ".wav" or ".m4a" or ".wma" => "", // Audio
                ".mp4" or ".mov" or ".avi" or ".wmv" => "", // Video
                _ => "",                                     // Document
            };
        }
    }
}
