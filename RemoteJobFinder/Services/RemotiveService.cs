using Microsoft.Extensions.Caching.Memory;
using RemoteJobFinder.Models;
using System.Globalization;
using System.Text.Json;

namespace RemoteJobFinder.Api.Services;

public class RemotiveService : IJobProvider
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RemotiveService> _logger;

    public RemotiveService(HttpClient http, IMemoryCache cache, ILogger<RemotiveService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct)
    {
        var url = BuildUrl(query, category);
        var cacheKey = $"remotive:{url}";

        if (_cache.TryGetValue(cacheKey, out List<JobDto>? cached) && cached is not null)
            return cached;

        try
        {
            var response = await _http.GetFromJsonAsync<RemotiveResponse>(url, ct);
            var jobs = response?.Jobs.Select(Map).ToList() ?? new List<JobDto>();
            _cache.Set(cacheKey, jobs, TimeSpan.FromHours(3));
            return jobs;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Remotive request failed");
            return new List<JobDto>();   // one failing source shouldn't break the whole search
        }
    }

    private static string BuildUrl(string? query, string? category)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(query))
            parts.Add($"search={Uri.EscapeDataString(query.Trim())}");
        if (!string.IsNullOrWhiteSpace(category))
            parts.Add($"category={Uri.EscapeDataString(category.Trim())}");

        return parts.Count == 0 ? "remote-jobs" : $"remote-jobs?{string.Join("&", parts)}";
    }

    private static JobDto Map(RemotiveJob j) => new()
    {
        Id = $"remotive-{j.Id}",
        Title = j.Title,
        Company = j.CompanyName,
        CompanyLogo = j.CompanyLogo,
        Location = string.IsNullOrWhiteSpace(j.CandidateRequiredLocation) ? "Worldwide" : j.CandidateRequiredLocation,
        Url = j.Url,
        Tags = j.Tags ?? new List<string>(),
        PostedAt = DateTimeOffset.TryParse(j.PublicationDate, CultureInfo.InvariantCulture,
                       DateTimeStyles.AssumeUniversal, out var d) ? d : null,
        Salary = string.IsNullOrWhiteSpace(j.Salary) ? null : j.Salary,
        Source = "Remotive",
        Description = TextCleaner.ToPlainText(j.Description, 3000),
    };
}