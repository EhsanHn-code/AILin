using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AILin.Assistant.Blazor;

/// <summary>
/// Tiny Markdown for chat answers: paragraphs, "-" lists, **bold**, `code` and [links](/path).
/// Everything is HTML-encoded first; links only to relative paths or https.
/// </summary>
public static partial class SimpleMarkdown
{
    public static string ToHtml(string markdown)
    {
        var builder = new StringBuilder();
        var inList = false;

        foreach (var raw in markdown.Replace("\r", "").Split('\n'))
        {
            var line = raw.TrimEnd();
            var item = ListItem().Match(line);

            if (item.Success)
            {
                if (!inList)
                {
                    builder.Append("<ul>");
                    inList = true;
                }

                builder.Append("<li>").Append(Inline(item.Groups[1].Value)).Append("</li>");
                continue;
            }

            if (inList)
            {
                builder.Append("</ul>");
                inList = false;
            }

            if (line.Length == 0)
            {
                continue;
            }

            var heading = Heading().Match(line);
            builder.Append(heading.Success ? $"<p><strong>{Inline(heading.Groups[1].Value)}</strong></p>" : $"<p>{Inline(line)}</p>");
        }

        if (inList)
        {
            builder.Append("</ul>");
        }

        return builder.ToString();
    }

    private static string Inline(string text)
    {
        var html = WebUtility.HtmlEncode(text);
        html = Link().Replace(html, m =>
        {
            var href = WebUtility.HtmlDecode(m.Groups[2].Value);
            return href.StartsWith('/') && !href.StartsWith("//", StringComparison.Ordinal) || href.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? $"<a href=\"{WebUtility.HtmlEncode(href)}\">{m.Groups[1].Value}</a>"
                : m.Groups[1].Value;
        });
        html = Bold().Replace(html, "<strong>$1</strong>");
        html = Code().Replace(html, "<code>$1</code>");
        return html;
    }

    [GeneratedRegex(@"^\s*(?:[-*]|\d+\.)\s+(.*)$")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"^#{1,6}\s+(.*)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex(@"`([^`]+)`")]
    private static partial Regex Code();
}
