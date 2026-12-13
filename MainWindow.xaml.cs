using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using SimplePstViewer.Models;
using SimplePstViewer.Services;

namespace SimplePstViewer;

public partial class MainWindow : Window
{
    /// <summary>Made-up host name the reading pane's pages are served from (never reaches the network).</summary>
    private const string Host = "pstview.local";
    private const string HostPrefix = "https://" + Host + "/";

    private readonly PstService _pst = new();
    private readonly Dictionary<string, (byte[] Data, string Mime)> _resources = new();

    private ICollectionView? _messageView;
    private CancellationTokenSource? _previewCts;
    private Task? _webViewInit;
    private int _folderRequest;
    private int _messageRequest;
    private int _pageCounter;

    private MessageContent? _current;
    private bool _pageReady;
    private bool _allowRemote;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closing += (_, _) => { _previewCts?.Cancel(); _pst.Dispose(); };
    }

    // ───────────────────────── Startup / WebView2 ─────────────────────────

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _webViewInit = InitWebViewAsync();

        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1]))
            await OpenFileAsync(args[1]);
    }

    private async Task InitWebViewAsync()
    {
        try
        {
            var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                          "SimplePstViewer", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, dataFolder);
            await Browser.EnsureCoreWebView2Async(env);

            var core = Browser.CoreWebView2;
            var s = core.Settings;
            s.IsScriptEnabled = false;            // email content never runs scripts
            s.AreDefaultScriptDialogsEnabled = false;
            s.AreDevToolsEnabled = false;
            s.IsWebMessageEnabled = false;
            s.AreBrowserAcceleratorKeysEnabled = false;
            s.IsGeneralAutofillEnabled = false;
            s.IsPasswordAutosaveEnabled = false;

            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnWebResourceRequested;
            core.NavigationStarting += OnNavigationStarting;
            core.NewWindowRequested += OnNewWindowRequested;
            core.NavigationCompleted += (_, e) =>
            {
                _pageReady = e.IsSuccess;
                CommandManager.InvalidateRequerySuggested();
            };
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                "The message viewer could not start. The Microsoft Edge WebView2 Runtime may be missing.\n\n" + ex.Message,
                "D.Orlo's Simple PST OST Viewer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Serves our generated pages and inline images; blocks internet content unless allowed.</summary>
    private void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var env = Browser.CoreWebView2.Environment;
        if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)) return;

        if (uri.Host.Equals(Host, StringComparison.OrdinalIgnoreCase))
        {
            var key = Uri.UnescapeDataString(uri.AbsolutePath);
            if (_resources.TryGetValue(key, out var r))
            {
                e.Response = env.CreateWebResourceResponse(new MemoryStream(r.Data), 200, "OK",
                    $"Content-Type: {r.Mime}\r\nCache-Control: no-store");
            }
            else
            {
                e.Response = env.CreateWebResourceResponse(null, 404, "Not Found", "");
            }
            return;
        }

        if ((uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !_allowRemote)
        {
            e.Response = env.CreateWebResourceResponse(null, 403, "Blocked", "");
            if (RemoteBar.Visibility != Visibility.Visible)
                RemoteBar.Visibility = Visibility.Visible;
        }
    }

    /// <summary>Links clicked inside an email open in the default browser, never in the reading pane.</summary>
    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (e.Uri.StartsWith(HostPrefix, StringComparison.OrdinalIgnoreCase) || e.Uri == "about:blank") return;
        e.Cancel = true;
        OpenExternal(e.Uri);
    }

    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        OpenExternal(e.Uri);
    }

    private void OpenExternal(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u)) return;
        if (u.Scheme is not ("http" or "https" or "mailto")) return;

        var ok = MessageBox.Show(this, $"Open this link in your web browser?\n\n{uri}", "Open link",
                                 MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (ok == MessageBoxResult.Yes)
        {
            try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
            catch (Exception ex) { SetStatus("Could not open link: " + ex.Message); }
        }
    }

    // ───────────────────────── File open / close ─────────────────────────

    private async void Open_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Open Outlook data file",
            Filter = "Outlook data files (*.pst;*.ost)|*.pst;*.ost|All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) == true)
            await OpenFileAsync(dlg.FileName);
    }

    private async Task OpenFileAsync(string path)
    {
        ResetMessageList();
        ClearReadingPane();
        FolderTree.ItemsSource = null;
        WelcomePanel.Visibility = Visibility.Visible;
        OpenProgress.Visibility = Visibility.Visible;
        SetStatus($"Opening {Path.GetFileName(path)}…");

        try
        {
            var root = await _pst.OpenAsync(path);
            FolderTree.ItemsSource = new[] { root };
            WelcomePanel.Visibility = Visibility.Collapsed;
            FilePathText.Text = path;
            Title = $"{Path.GetFileName(path)} – D.Orlo's Simple PST OST Viewer";
            SetStatus($"Opened {Path.GetFileName(path)}");

            // Select the inbox if there is one, else the first folder.
            // Folder counts are not always filled in (OSTs), so prefer the inbox by name.
            var start = FindFolder(root, n => n.Name.Equals("Inbox", StringComparison.OrdinalIgnoreCase))
                        ?? FindFolder(root, n => n.TotalCount > 0)
                        ?? root.Children.FirstOrDefault();
            if (start != null) ExpandParents(root, start);
            if (start != null) start.IsSelected = true;
            else ShowListPlaceholder("This file has no folders.", "");
        }
        catch (Exception ex)
        {
            FilePathText.Text = "";
            Title = "D.Orlo's Simple PST OST Viewer";
            SetStatus("Could not open the file.");
            MessageBox.Show(this, $"This file could not be opened as an Outlook data file.\n\n{ex.Message}",
                            "D.Orlo's Simple PST OST Viewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            OpenProgress.Visibility = Visibility.Collapsed;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private static FolderNode? FindFolder(FolderNode node, Func<FolderNode, bool> match)
    {
        foreach (var c in node.Children)
        {
            if (match(c)) return c;
            var found = FindFolder(c, match);
            if (found != null) return found;
        }
        return null;
    }

    private static bool ExpandParents(FolderNode node, FolderNode target)
    {
        foreach (var c in node.Children)
        {
            if (c == target || ExpandParents(c, target))
            {
                node.IsExpanded = true;
                return true;
            }
        }
        return false;
    }

    private async void Close_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        _previewCts?.Cancel();
        ResetMessageList();
        ClearReadingPane();
        FolderTree.ItemsSource = null;
        await _pst.CloseAsync();
        FilePathText.Text = "";
        Title = "D.Orlo's Simple PST OST Viewer";
        WelcomePanel.Visibility = Visibility.Visible;
        SetStatus("File closed");
        CommandManager.InvalidateRequerySuggested();
    }

    private void Exit_Executed(object sender, ExecutedRoutedEventArgs e) => Close();

    private void FileOpen_CanExecute(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = _pst.IsOpen;

    private void MessageShown_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        => e.CanExecute = _current != null && _pageReady && Browser.CoreWebView2 != null;

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = GetDroppedFile(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        var file = GetDroppedFile(e);
        if (file != null) await OpenFileAsync(file);
    }

    private static string? GetDroppedFile(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } files) return null;
        var ext = Path.GetExtension(files[0]).ToLowerInvariant();
        return ext is ".pst" or ".ost" ? files[0] : null;
    }

    // ───────────────────────── Folders & message list ─────────────────────────

    private async void FolderTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is not FolderNode node) return;

        var request = ++_folderRequest;
        _previewCts?.Cancel();
        ClearReadingPane();
        FolderTitle.Text = node.Name;
        FolderCount.Text = "";

        if (node.Folder == null)
        {
            ResetMessageList();
            ShowListPlaceholder("Choose a folder on the left.", "");
            return;
        }

        MessageList.ItemsSource = null;
        ShowListPlaceholder("Loading messages…", "", loading: true);
        SetStatus($"Loading {node.Name}…");

        List<MessageItem> items;
        try
        {
            items = await _pst.LoadMessagesAsync(node.Folder);
        }
        catch (Exception ex)
        {
            if (request != _folderRequest) return;
            ShowListPlaceholder("This folder could not be read.\n" + ex.Message, "");
            SetStatus("Could not read folder");
            return;
        }
        if (request != _folderRequest) return; // user already picked another folder

        var unread = items.Count(i => i.IsUnread);
        FolderTitle.Text = unread > 0 ? $"{node.Name} ({unread:N0})" : node.Name;
        FolderCount.Text = items.Count == 1 ? "1 message" : $"{items.Count:N0} messages";

        if (items.Count == 0)
        {
            ResetMessageList();
            ShowListPlaceholder("This folder is empty.", "");
            SetStatus($"{node.Name}: empty");
            return;
        }

        var cvs = new CollectionViewSource { Source = items };
        cvs.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MessageItem.Group)));
        _messageView = cvs.View;
        _messageView.Filter = FilterMessage;
        MessageList.ItemsSource = _messageView;
        HideListPlaceholder();
        UpdateSearchState();
        SetStatus($"{node.Name}: {items.Count:N0} messages, {unread:N0} unread");
        var first = _messageView.Cast<object>().FirstOrDefault();
        if (first != null)
        {
            MessageList.SelectedItem = first;
            MessageList.ScrollIntoView(first);
        }

        _previewCts = new CancellationTokenSource();
        var token = _previewCts.Token;
        try { await _pst.LoadPreviewsAsync(items, token); }
        catch { /* previews are optional */ }
    }

    private void ResetMessageList()
    {
        _messageView = null;
        MessageList.ItemsSource = null;
        FolderTitle.Text = "";
        FolderCount.Text = "";
        HideListPlaceholder();
    }

    private void ShowListPlaceholder(string text, string glyph, bool loading = false)
    {
        ListPlaceholderText.Text = text;
        ListPlaceholderIcon.Text = glyph;
        ListProgress.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
        ListPlaceholder.Visibility = Visibility.Visible;
    }

    private void HideListPlaceholder() => ListPlaceholder.Visibility = Visibility.Collapsed;

    // ───────────────────────── Search ─────────────────────────

    private bool FilterMessage(object o)
    {
        var q = SearchBox.Text.Trim();
        if (q.Length == 0) return true;
        var m = (MessageItem)o;
        return Contains(m.Subject, q) || Contains(m.From, q) || Contains(m.FromAddress, q) ||
               Contains(m.To, q) || Contains(m.Preview, q);

        static bool Contains(string s, string q) => s.Contains(q, StringComparison.CurrentCultureIgnoreCase);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchPlaceholder.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ClearSearchButton.Visibility = SearchBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        _messageView?.Refresh();
        UpdateSearchState();
    }

    private void UpdateSearchState()
    {
        if (_messageView == null) return;
        var total = (_messageView.SourceCollection as System.Collections.ICollection)?.Count ?? 0;
        if (SearchBox.Text.Trim().Length > 0)
        {
            var shown = _messageView.Cast<object>().Count();
            FolderCount.Text = $"{shown:N0} of {total:N0}";
        }
        else
        {
            FolderCount.Text = total == 1 ? "1 message" : $"{total:N0} messages";
        }

        if (SearchBox.Text.Trim().Length > 0 && _messageView.IsEmpty)
            ShowListPlaceholder("No messages match your search.", "");
        else if (ListProgress.Visibility != Visibility.Visible)
            HideListPlaceholder();
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) SearchBox.Clear();
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e) => SearchBox.Clear();

    private void Find_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    // ───────────────────────── Reading pane ─────────────────────────

    private async void MessageList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MessageList.SelectedItem is not MessageItem item)
        {
            ClearReadingPane();
            return;
        }

        var request = ++_messageRequest;
        MessageContent content;
        try
        {
            content = await _pst.LoadContentAsync(item);
        }
        catch (Exception ex)
        {
            if (request != _messageRequest) return;
            SetStatus("Could not read message: " + ex.Message);
            return;
        }
        if (request != _messageRequest) return;

        _allowRemote = false;
        await ShowMessageAsync(content);
    }

    private async Task ShowMessageAsync(MessageContent content)
    {
        var item = content.Item;
        _current = content;
        _pageReady = false;

        ReadSubject.Text = item.Subject;
        ReadFrom.Text = item.From;
        ReadFromAddress.Text = string.IsNullOrEmpty(item.FromAddress) || item.FromAddress == item.From ? "" : $"<{item.FromAddress}>";
        ReadInitials.Text = item.Initials;
        ReadAvatar.Background = item.AvatarBrush;
        ReadTo.Text = string.IsNullOrWhiteSpace(content.To) ? "" : "To: " + content.To;
        ReadTo.Visibility = ReadTo.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        ReadCc.Text = string.IsNullOrWhiteSpace(content.Cc) ? "" : "Cc: " + content.Cc;
        ReadCc.Visibility = ReadCc.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        ReadDate.Text = item.Date?.ToString("ddd M/d/yyyy h:mm tt") ?? "";
        ReadDate.ToolTip = item.FullDateText;
        AttachmentList.ItemsSource = content.Attachments;
        AttachmentList.Visibility = content.Attachments.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        SaveAllButton.IsEnabled = content.Attachments.Count > 0;
        RemoteBar.Visibility = Visibility.Collapsed;

        ReadingPlaceholder.Visibility = Visibility.Collapsed;
        ReadingPane.Visibility = Visibility.Visible;

        if (_webViewInit != null) await _webViewInit;
        if (Browser.CoreWebView2 == null) return;

        // Each page gets its own path so nothing is served from cache.
        var page = ++_pageCounter;
        var basePath = $"/m{page}/";
        _resources.Clear();
        foreach (var (cid, res) in content.InlineResources)
            _resources[basePath + "cid/" + cid] = (res.Data, res.MimeType);

        var html = HtmlBuilder.Build(content, HostPrefix + $"m{page}/cid/");
        _resources[basePath + "index.html"] = (Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8");

        Browser.CoreWebView2.Navigate(HostPrefix + $"m{page}/index.html");
        SetStatus(content.Attachments.Count switch
        {
            0 => item.Subject,
            1 => $"{item.Subject}  ·  1 attachment",
            var n => $"{item.Subject}  ·  {n} attachments",
        });
        CommandManager.InvalidateRequerySuggested();
    }

    private void ClearReadingPane()
    {
        _messageRequest++;
        _current = null;
        _pageReady = false;
        ReadingPane.Visibility = Visibility.Collapsed;
        ReadingPlaceholder.Visibility = Visibility.Visible;
        AttachmentList.ItemsSource = null;
        SaveAllButton.IsEnabled = false;
        _resources.Clear();
        if (Browser.CoreWebView2 != null) Browser.CoreWebView2.Navigate("about:blank");
        CommandManager.InvalidateRequerySuggested();
    }

    private async void ShowRemote_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        _allowRemote = true;
        await ShowMessageAsync(_current);
    }

    // ───────────────────────── Attachments ─────────────────────────

    private async void Attachment_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not AttachmentItem att) return;

        var dlg = new SaveFileDialog
        {
            Title = "Save attachment",
            FileName = SafeFileName(att.FileName),
            Filter = "All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != true) return;

        try
        {
            await _pst.SaveAttachmentAsync(att, dlg.FileName);
            SetStatus($"Saved {Path.GetFileName(dlg.FileName)}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"The attachment could not be saved.\n\n{ex.Message}", "Save attachment",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveAll_Click(object sender, RoutedEventArgs e)
    {
        if (_current is not { Attachments.Count: > 0 } content) return;

        var dlg = new OpenFolderDialog { Title = "Choose a folder for the attachments" };
        if (dlg.ShowDialog(this) != true) return;

        int saved = 0;
        var errors = new List<string>();
        foreach (var att in content.Attachments)
        {
            try
            {
                var path = UniquePath(Path.Combine(dlg.FolderName, SafeFileName(att.FileName)));
                await _pst.SaveAttachmentAsync(att, path);
                saved++;
            }
            catch (Exception ex)
            {
                errors.Add($"{att.FileName}: {ex.Message}");
            }
        }

        SetStatus($"Saved {saved} of {content.Attachments.Count} attachments to {dlg.FolderName}");
        if (errors.Count > 0)
            MessageBox.Show(this, "Some attachments could not be saved:\n\n" + string.Join("\n", errors),
                            "Save attachments", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private static string SafeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        name = name.Trim().TrimEnd('.');
        if (name.Length > 150) name = name[..150];
        return string.IsNullOrWhiteSpace(name) ? "attachment" : name;
    }

    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var stem = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (int i = 2; ; i++)
        {
            var p = Path.Combine(dir, $"{stem} ({i}){ext}");
            if (!File.Exists(p)) return p;
        }
    }

    // ───────────────────────── Print / PDF ─────────────────────────

    private void Print_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        try { Browser.CoreWebView2?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); }
        catch (Exception ex) { SetStatus("Could not print: " + ex.Message); }
    }

    private async void ExportPdf_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        if (_current == null || Browser.CoreWebView2 == null) return;

        var dlg = new SaveFileDialog
        {
            Title = "Export to PDF",
            Filter = "PDF document (*.pdf)|*.pdf",
            FileName = SafeFileName(_current.Item.Subject) + ".pdf",
        };
        if (dlg.ShowDialog(this) != true) return;

        try
        {
            SetStatus("Creating PDF…");
            var settings = Browser.CoreWebView2.Environment.CreatePrintSettings();
            settings.ShouldPrintHeaderAndFooter = false;
            settings.ShouldPrintBackgrounds = true;
            settings.MarginTop = settings.MarginBottom = 0.6;
            settings.MarginLeft = settings.MarginRight = 0.6;

            var ok = await Browser.CoreWebView2.PrintToPdfAsync(dlg.FileName, settings);
            if (!ok) throw new IOException("The PDF could not be written. Is the file open in another program?");
            SetStatus($"Saved PDF: {dlg.FileName}");
        }
        catch (Exception ex)
        {
            SetStatus("PDF export failed");
            MessageBox.Show(this, $"The PDF could not be created.\n\n{ex.Message}", "Export to PDF",
                            MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ───────────────────────── Misc ─────────────────────────

    private void About_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "D.Orlo's Simple PST OST Viewer 1.0\n\nA small, read-only viewer for Outlook .pst and .ost files.\n\n" +
            "Uses XstReader (Ms-PL) to read Outlook data files and Microsoft Edge WebView2 to show messages.",
            "About D.Orlo's Simple PST OST Viewer", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SetStatus(string text) => StatusText.Text = text;
}
