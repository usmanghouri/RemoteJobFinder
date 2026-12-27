using System.Globalization;
using System.Text.Json;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public static class JsonText
{
    // Reads a JSON value that may be a string ("a, b") or an array (["a", "b"]).
    public static List<string> ReadStrings(JsonElement e)
    {
        var list = new List<string>();
        switch (e.ValueKind)
        {
            case JsonValueKind.String:
                {
                    var s = e.GetString();
                    if (!string.IsNullOrWhiteSpace(s))
                        list.AddRange(s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                    break;
                }
            case JsonValueKind.Array:
                {
                    foreach (var item in e.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.String) continue;
                        var s = item.GetString();
                        if (!string.IsNullOrWhiteSpace(s))
                            list.Add(s.Trim());
                    }
                    break;
                }
        }
        return list;
    }
}

public static class JobFormat
{
    public static string? Salary(double? min, double? max, string? currency, string? period)
    {
        var lo = min is > 0 ? min.Value : 0;
        var hi = max is > 0 ? max.Value : 0;
        if (lo == 0 && hi == 0) return null;

        var inv = CultureInfo.InvariantCulture;
        var range = lo > 0 && hi > 0 && lo != hi
            ? $"{lo.ToString("N0", inv)} - {hi.ToString("N0", inv)}"
            : Math.Max(lo, hi).ToString("N0", inv);

        var cur = string.IsNullOrWhiteSpace(currency) ? "" : currency.Trim().ToUpperInvariant() + " ";
        var per = period?.Trim().ToLowerInvariant() switch
        {
            "hourly" => " / hour",
            "weekly" => " / week",
            "fortnightly" => " / 2 weeks",
            "monthly" => " / month",
            "annual" or "yearly" => " / year",
            _ => ""
        };
        return $"{cur}{range}{per}";
    }
}

public static class JobTextFilter
{
    // Permissive local filter: every word of the query must appear somewhere in the job text.
    // (JobMatcher applies the strict, word-boundary scoring afterwards.)
    public static bool Matches(JobDto job, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;

        var tokens = query
            .Split(new[] { ' ', ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length >= 2)
            .ToList();

        if (tokens.Count == 0) return true;

        var text = $"{job.Title} {job.Company} {string.Join(' ', job.Tags)} {job.Description}".ToLowerInvariant();
        return tokens.All(t => text.Contains(t));
    }
}
