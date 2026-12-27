using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using RemoteJobFinder.Api.Services;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class JobicyService : IJobProvider
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<JobicyService> _logger;

    public JobicyService(HttpClient http, IMemoryCache cache, ILogger<JobicyService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct)
    {
        // Jobicy's categories differ from Remotive's, so skip it when one is chosen
        if (!string.IsNullOrWhiteSpace(category)) return new List<JobDto>();

        var q = query?.Trim() ?? "";

        // Jobicy's keyword search accepts 3-50 characters
        if (q.Length is >= 3 and <= 50)
            return await FetchAsync(q, ct);

        var all = await FetchAsync("", ct);
        return q.Length == 0 ? all : all.Where(j => JobTextFilter.Matches(j, q)).ToList();
    }

    private async Task<List<JobDto>> FetchAsync(string tag, CancellationToken ct)
    {
        var cacheKey = $"jobicy:{tag.ToLowerInvariant()}";
        if (_cache.TryGetValue(cacheKey, out List<JobDto>? cached) && cached is not null)
            return cached;

        var url = tag.Length == 0
            ? "api/jobs?count=200"
            : $"api/jobs?count=100&tag={Uri.EscapeDataString(tag)}";

        var jobs = new List<JobDto>();
        var ok = true;

        try
        {
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Jobicy returned {Status} for {Url}", (int)response.StatusCode, url);
                ok = false;
            }
            else
            {
                var data = await response.Content.ReadFromJsonAsync<JobicyResponse>(ct);
                foreach (var item in data?.Jobs ?? new List<JobicyJob>())
                {
                    var job = Map(item);
                    if (job is not null) jobs.Add(job);
                }
            }
        }
        catch (Exception ex) when ((ex is HttpRequestException or JsonException or TaskCanceledException) && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Jobicy request failed");
            ok = false;
        }

        // Jobicy asks for no more than one automated sync per hour, so cache for an hour
        _cache.Set(cacheKey, jobs, ok ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(2));
        return jobs;
    }

    private static JobDto? Map(JobicyJob j)
    {
        if (string.IsNullOrWhiteSpace(j.JobTitle) || string.IsNullOrWhiteSpace(j.Url)) return null;

        var geo = JsonText.ReadStrings(j.JobGeo);
        var location = geo.Count == 0 || geo.Any(g => g.Equals("anywhere", StringComparison.OrdinalIgnoreCase))
            ? "Worldwide"
            : string.Join(", ", geo);

        var tags = new List<string>();
        tags.AddRange(JsonText.ReadStrings(j.JobIndustry));
        tags.AddRange(JsonText.ReadStrings(j.JobType));
        if (!string.IsNullOrWhiteSpace(j.JobLevel) && !j.JobLevel.Equals("any", StringComparison.OrdinalIgnoreCase))
            tags.Add(j.JobLevel.Trim());

        return new JobDto
        {
            Id = $"jobicy-{j.Id}",
            Title = j.JobTitle.Trim(),
            Company = j.CompanyName?.Trim() ?? "",
            CompanyLogo = string.IsNullOrWhiteSpace(j.CompanyLogo) ? null : j.CompanyLogo,
            Location = location,
            Url = j.Url, // canonical Jobicy link, kept as the source link
            Tags = tags.Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList(),
            PostedAt = DateTimeOffset.TryParse(j.PubDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d) ? d : null,
            Salary = JobFormat.Salary(j.SalaryMin, j.SalaryMax, j.SalaryCurrency, j.SalaryPeriod),
            Description = TextCleaner.ToPlainText(j.JobDescription ?? j.JobExcerpt, 3000),
            Source = "Jobicy"
        };
    }
}
