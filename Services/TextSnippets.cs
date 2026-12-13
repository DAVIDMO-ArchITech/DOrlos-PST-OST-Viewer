using System.Net;
using System.Text.RegularExpressions;

namespace SimplePstViewer.Services;

/// <summary>Makes short one-line previews of message bodies for the message list.</summary>
public static partial class TextSnippets
{
    private const int MaxLength = 160;

    public static string FromPlain(string text) => Collapse(text);

    public static string FromHtml(string html)
    {
        if (string.IsNullOrEmpty(html)) return "";
        if (html.Length > 200_000) html = html[..200_000];
        html = InvisibleBlocks().Replace(html, " ");
        html = Tags().Replace(html, " ");
        return Collapse(WebUtility.HtmlDecode(html));
    }

    public static string FromRtf(string rtf)
    {
        if (string.IsNullOrEmpty(rtf)) return "";
        if (rtf.Length > 200_000) rtf = rtf[..200_000];
        var s = RtfIgnorableGroups().Replace(rtf, " ");
        s = RtfHex().Replace(s, "");
        s = RtfControlWords().Replace(s, " ");
        s = s.Replace("{", "").Replace("}", "");
        return Collapse(s);
    }

    private static string Collapse(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = Whitespace().Replace(s.Replace('\u00A0', ' ').Replace("\u200B", ""), " ").Trim();
        return s.Length > MaxLength ? s[..MaxLength] : s;
    }

    [GeneratedRegex(@"<(head|style|script|title)\b[^>]*>.*?</\1\s*>|<!--.*?-->", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex InvisibleBlocks();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\{\\\*[^{}]*(\{[^{}]*\}[^{}]*)*\}|\{\\(fonttbl|colortbl|stylesheet|info)[^{}]*(\{[^{}]*\}[^{}]*)*\}")]
    private static partial Regex RtfIgnorableGroups();

    [GeneratedRegex(@"\\'[0-9a-fA-F]{2}")]
    private static partial Regex RtfHex();

    [GeneratedRegex(@"\\[a-zA-Z]+-?\d* ?|\\[^a-zA-Z]")]
    private static partial Regex RtfControlWords();
}
