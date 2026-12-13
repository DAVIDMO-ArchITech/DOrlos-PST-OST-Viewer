using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using SimplePstViewer.Models;

namespace SimplePstViewer.Services;

/// <summary>Turns a message into one HTML page for the reading pane, printing and PDF export.</summary>
public static partial class HtmlBuilder
{
    private const string BaseCss = """
        html, body { background: #ffffff; }
        body { font-family: 'Segoe UI', system-ui, sans-serif; font-size: 14px; color: #1f1f1f;
               margin: 18px 24px; overflow-wrap: anywhere; }
        img { max-width: 100%; height: auto; }
        pre.spv-plain { white-space: pre-wrap; font-family: 'Segoe UI', system-ui, sans-serif; font-size: 14px; margin: 0; }
        a { color: #1A6FD1; }
        ::-webkit-scrollbar { width: 10px; height: 10px; }
        ::-webkit-scrollbar-track { background: transparent; }
        ::-webkit-scrollbar-thumb { background: #C9CED6; border-radius: 5px; border: 2px solid #fff; }
        ::-webkit-scrollbar-thumb:hover { background: #A9AFB8; }
        .spv-print-header { display: none; }
        @media print {
            body { margin: 0; }
            .spv-print-header { display: block; font-family: 'Segoe UI', system-ui, sans-serif; color: #000;
                                border-bottom: 1px solid #999; padding-bottom: 10px; margin-bottom: 16px; }
            .spv-print-header h1 { font-size: 18px; margin: 0 0 8px 0; }
            .spv-print-header table { border-collapse: collapse; font-size: 12px; }
            .spv-print-header td { padding: 1px 10px 1px 0; vertical-align: top; }
            .spv-print-header td.k { font-weight: 600; white-space: nowrap; }
        }
        """;

    /// <summary>Builds the page. Inline (cid:) images are pointed at <paramref name="cidBaseUrl"/>.</summary>
    public static string Build(MessageContent content, string cidBaseUrl)
    {
        var header = BuildPrintHeader(content);
        string html;

        switch (content.Format)
        {
            case BodyFormat.Html when !string.IsNullOrWhiteSpace(content.BodyText):
                html = InjectIntoHtml(content.BodyText, header);
                html = CidRegex().Replace(html, m => cidBaseUrl + Uri.EscapeDataString(m.Groups[1].Value.Trim('<', '>')));
                break;

            case BodyFormat.Rtf:
                html = WrapPlain(RtfToText(content.BodyText), header);
                break;

            default:
                html = WrapPlain(content.BodyText, header);
                break;
        }

        return html;
    }

    private static string BuildPrintHeader(MessageContent c)
    {
        static string E(string s) => WebUtility.HtmlEncode(s);
        var sb = new StringBuilder();
        sb.Append("<div class=\"spv-print-header\">");
        sb.Append("<h1>").Append(E(c.Item.Subject)).Append("</h1><table>");
        var from = string.IsNullOrEmpty(c.Item.FromAddress) ? c.Item.From : $"{c.Item.From} <{c.Item.FromAddress}>";
        Row("From", from);
        Row("Sent", c.Item.FullDateText);
        Row("To", c.To);
        Row("Cc", c.Cc);
        if (c.Attachments.Count > 0) Row("Attachments", string.Join("; ", c.Attachments.Select(a => a.FileName)));
        sb.Append("</table></div>");
        return sb.ToString();

        void Row(string k, string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return;
            sb.Append("<tr><td class=\"k\">").Append(E(k)).Append(":</td><td>").Append(E(v)).Append("</td></tr>");
        }
    }

    private static string InjectIntoHtml(string html, string header)
    {
        var style = $"<style>{BaseCss}</style>";

        // Style goes first in <head> so the email's own CSS still wins.
        var head = HeadOpenRegex().Match(html);
        html = head.Success ? html.Insert(head.Index + head.Length, style) : style + html;

        var body = BodyOpenRegex().Match(html);
        html = body.Success ? html.Insert(body.Index + body.Length, header) : header + html;
        return html;
    }

    private static string WrapPlain(string text, string header)
    {
        var encoded = EncodeAndLinkify(text ?? "");
        return $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"><style>{BaseCss}</style></head>" +
               $"<body>{header}<pre class=\"spv-plain\">{encoded}</pre></body></html>";
    }

    /// <summary>HTML-encodes plain text and turns URLs into links (matched before encoding).</summary>
    private static string EncodeAndLinkify(string text)
    {
        var sb = new StringBuilder(text.Length + 64);
        int last = 0;
        foreach (Match m in UrlRegex().Matches(text))
        {
            sb.Append(WebUtility.HtmlEncode(text[last..m.Index]));
            var url = m.Value;
            var href = url.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "http://" + url : url;
            sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(href)).Append("\">")
              .Append(WebUtility.HtmlEncode(url)).Append("</a>");
            last = m.Index + m.Length;
        }
        sb.Append(WebUtility.HtmlEncode(text[last..]));
        return sb.ToString();
    }

    /// <summary>Converts RTF to plain text using WPF's RTF reader. Must run on the UI thread.</summary>
    private static string RtfToText(string rtf)
    {
        if (string.IsNullOrWhiteSpace(rtf)) return "";
        if (!rtf.TrimStart().StartsWith("{\\rtf", StringComparison.Ordinal)) return rtf;
        try
        {
            var doc = new FlowDocument();
            var range = new TextRange(doc.ContentStart, doc.ContentEnd);
            using var ms = new MemoryStream(Encoding.Latin1.GetBytes(rtf));
            range.Load(ms, DataFormats.Rtf);
            return range.Text;
        }
        catch
        {
            return rtf;
        }
    }

    [GeneratedRegex(@"<head(\s[^>]*)?>", RegexOptions.IgnoreCase)]
    private static partial Regex HeadOpenRegex();

    [GeneratedRegex(@"<body(\s[^>]*)?>", RegexOptions.IgnoreCase)]
    private static partial Regex BodyOpenRegex();

    [GeneratedRegex(@"cid:([^""'\s)>]+)", RegexOptions.IgnoreCase)]
    private static partial Regex CidRegex();

    [GeneratedRegex(@"\b(?:https?://|www\.)[^\s<>""]+[^\s<>"".,;:!?)\]]", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();
}
