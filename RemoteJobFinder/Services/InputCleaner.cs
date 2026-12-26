namespace RemoteJobFinder.Services;

public static class InputCleaner
{
    public static List<string> CleanList(IEnumerable<string>? items, int max) =>
        (items ?? Enumerable.Empty<string>())
            .Select(s => (s ?? "").Trim())
            .Where(s => s.Length is >= 1 and <= 60)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();
}