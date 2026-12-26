using System.Net;
using System.Text.RegularExpressions;

namespace RemoteJobFinder.Api.Services;

public static class TextCleaner
{
    public static string ToPlainText(string? html, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(html)) return "";

        var text = Regex.Replace(html, @"<(br|/p|/li|/h[1-6])\s*/?>", "\n", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"[ \t]+", " ");
        text = Regex.Replace(text, @"\s*\n\s*\n\s*", "\n\n").Trim();

        return text.Length <= maxLength ? text : text[..maxLength] + "...";
    }
}