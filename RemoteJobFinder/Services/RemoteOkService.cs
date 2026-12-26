using Microsoft.Extensions.Caching.Memory;
using RemoteJobFinder.Models;
using System.Globalization;
using System.Text.Json;

namespace RemoteJobFinder.Api.Services;

public class RemoteOkService : IJobProvider
{
    private const string CacheKey = "remoteok:all";
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RemoteOkService> _logger;

    public RemoteOkService(HttpClient http, IMemoryCache cache, ILogger<RemoteOkService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct)
    {
        // RemoteOK has no categories, so when one is chosen we skip this source.
        if (!string.IsNullOrWhiteSpace(category))
            return new List<JobDto>();

        var all = await GetAllAsync(ct);

        if (string.IsNullOrWhiteSpace(query))
            return all;

        var q = query.Trim();
        return all.Where(j =>
                j.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                j.Company.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                j.Tags.Any(t => t.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private async Task<List<JobDto>> GetAllAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out List<JobDto>? cached) && cached is not null)
            return cached;

        try
        {
            var raw = await _http.GetFromJsonAsync<List<RemoteOkJob>>("api", ct) ?? new();

            // first element is a legal notice, not a job
            var jobs = raw
                .Where(j => !string.IsNullOrWhiteSpace(j.Position) && !string.IsNullOrWhiteSpace(j.Url))
                .Select(Map)
                .ToList();

            _cache.Set(CacheKey, jobs, TimeSpan.FromMinutes(20));
            return jobs;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "RemoteOK request failed");
            return new List<JobDto>();
        }
    }

    private static JobDto Map(RemoteOkJob j) => new()
    {
        Id = $"remoteok-{j.Url}",
        Title = j.Position ?? "",
        Company = j.Company ?? "",
        CompanyLogo = j.CompanyLogo,
        Location = string.IsNullOrWhiteSpace(j.Location) ? "Worldwide" : j.Location,
        Url = j.Url ?? "",
        Tags = j.Tags ?? new List<string>(),
        PostedAt = DateTimeOffset.TryParse(j.Date, CultureInfo.InvariantCulture,
                       DateTimeStyles.AssumeUniversal, out var d) ? d : null,
        Salary = j.SalaryMin > 0 ? $"${j.SalaryMin:N0} - ${j.SalaryMax:N0}" : null,
        Source = "RemoteOK"
    };
}