using System.Globalization;
using System.Windows.Media;
using XstReader;

namespace SimplePstViewer.Models;

/// <summary>One row in the message list. Only the light header fields are read up front.</summary>
public sealed class MessageItem : ObservableObject
{
    private string _preview = "";

    /// <summary>First line of the body, filled in the background after the list loads.</summary>
    public string Preview { get => _preview; set => Set(ref _preview, value); }
    internal bool PreviewLoaded { get; set; }

    private static readonly Brush[] AvatarBrushes = new[]
    {
        "#E8743B", "#19A979", "#5899DA", "#945ECF", "#ED4A7B", "#13A4B4",
        "#525DF4", "#BF399E", "#6C8893", "#EE6868", "#2F6497", "#D08C00",
    }.Select(c =>
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c));
        b.Freeze();
        return (Brush)b;
    }).ToArray();

    public MessageItem(XstMessage message, string from, string fromAddress, string to, string subject,
                       DateTime? date, bool isRead, bool hasAttachments, bool isHighImportance)
    {
        Message = message;
        From = string.IsNullOrWhiteSpace(from) ? (string.IsNullOrWhiteSpace(fromAddress) ? "(unknown sender)" : fromAddress) : from;
        FromAddress = fromAddress;
        To = to;
        Subject = string.IsNullOrWhiteSpace(subject) ? "(no subject)" : subject;
        Date = date;
        IsRead = isRead;
        HasAttachments = hasAttachments;
        IsHighImportance = isHighImportance;
        Initials = MakeInitials(From);
        AvatarBrush = AvatarBrushes[(int)((uint)StableHash(From) % AvatarBrushes.Length)];
        Group = MakeGroup(date);
        DateText = MakeDateText(date);
    }

    public XstMessage Message { get; }
    public string From { get; }
    public string FromAddress { get; }
    public string To { get; }
    public string Subject { get; }
    public DateTime? Date { get; }
    public bool IsRead { get; }
    public bool IsUnread => !IsRead;
    public bool HasAttachments { get; }
    public bool IsHighImportance { get; }
    public string Initials { get; }
    public Brush AvatarBrush { get; }
    public string Group { get; }
    public string DateText { get; }

    public string FullDateText => Date?.ToString("dddd, MMMM d, yyyy h:mm tt", CultureInfo.CurrentCulture) ?? "";

    internal static string MakeInitials(string name)
    {
        var cleaned = new string(name.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) || c == '@' || c == '.').ToArray());
        if (cleaned.Contains('@')) cleaned = cleaned.Split('@')[0].Replace('.', ' ');
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                           .Where(w => char.IsLetterOrDigit(w[0])).ToArray();
        if (words.Length == 0) return "?";
        if (words.Length == 1) return char.ToUpper(words[0][0]).ToString();
        return $"{char.ToUpper(words[0][0])}{char.ToUpper(words[^1][0])}";
    }

    internal static Brush BrushFor(string name) =>
        AvatarBrushes[(int)((uint)StableHash(name) % AvatarBrushes.Length)];

    private static int StableHash(string s)
    {
        unchecked
        {
            int h = 23;
            foreach (var c in s) h = h * 31 + c;
            return h;
        }
    }

    private static string MakeGroup(DateTime? date)
    {
        if (date is null) return "No date";
        var today = DateTime.Today;
        var d = date.Value.Date;
        if (d == today) return "Today";
        if (d == today.AddDays(-1)) return "Yesterday";
        if (d > today.AddDays(-7) && d < today) return d.ToString("dddd", CultureInfo.CurrentCulture);
        if (d > today) return "Future";
        if (d.Year == today.Year) return d.ToString("MMMM", CultureInfo.CurrentCulture);
        return d.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
    }

    private static string MakeDateText(DateTime? date)
    {
        if (date is null) return "";
        var today = DateTime.Today;
        var d = date.Value;
        if (d.Date == today) return d.ToString("t", CultureInfo.CurrentCulture);
        if (d.Date > today.AddDays(-7) && d.Date < today) return d.ToString("ddd ", CultureInfo.CurrentCulture) + d.ToString("t", CultureInfo.CurrentCulture);
        return d.ToString("d", CultureInfo.CurrentCulture);
    }
}
