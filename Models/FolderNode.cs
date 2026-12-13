using System.Collections.ObjectModel;
using XstReader;

namespace SimplePstViewer.Models;

/// <summary>A folder in the left-hand folder tree.</summary>
public sealed class FolderNode : ObservableObject
{
    private bool _isExpanded;
    private bool _isSelected;

    public FolderNode(string name, XstFolder? folder, int total, int unread, bool isRoot = false)
    {
        Name = name;
        Folder = folder;
        TotalCount = total;
        UnreadCount = unread;
        IsRoot = isRoot;
        Glyph = isRoot ? "" : GlyphFor(name);
    }

    public string Name { get; }
    public XstFolder? Folder { get; }
    public int TotalCount { get; }
    public int UnreadCount { get; }
    public bool IsRoot { get; }
    public string Glyph { get; }
    public ObservableCollection<FolderNode> Children { get; } = new();

    /// <summary>Unread count shown in the tree, blank when zero.</summary>
    public string CountText => UnreadCount > 0 ? UnreadCount.ToString("N0") : "";

    public bool IsExpanded { get => _isExpanded; set => Set(ref _isExpanded, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }

    private static string GlyphFor(string name)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("inbox")) return "";            // Mail
        if (n.Contains("sent")) return "";             // Send
        if (n.Contains("outbox")) return "";           // Open in new window
        if (n.Contains("deleted") || n.Contains("trash") || n.Contains("bin")) return ""; // Delete
        if (n.Contains("draft")) return "";            // Edit
        if (n.Contains("junk") || n.Contains("spam")) return ""; // Warning
        if (n.Contains("archive")) return "";          // Package
        if (n.Contains("calendar")) return "";         // Calendar
        if (n.Contains("contact")) return "";          // Contact
        if (n.Contains("task")) return "";             // Checkbox
        if (n.Contains("note")) return "";             // Note
        if (n.Contains("journal")) return "";          // Document
        return "";                                     // Folder
    }
}
