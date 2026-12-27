using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using RemoteJobFinder.Api.Services;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class HimalayasService : IJobProvider
{
    private const int MaxPages = 2; // 20 jobs per page
    private const int PageSize = 20;
    private static readonly SemaphoreSlim Gate = new(2); // at most 2 requests at once

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<HimalayasService> _logger;

    public HimalayasService(HttpClient http, IMemoryCache cache, ILogger<HimalayasService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct)
    {
        // Himalayas has no categories like Remotive's, so skip it when one is chosen
        if (!string.IsNullOrWhiteSpace(category)) return new List<JobDto>();

        var q = query?.Trim() ?? "";
        var cacheKey = $"himalayas:{q.ToLowerInvariant()}";
        if (_cache.TryGetValue(cacheKey, out List<JobDto>? cached) && cached is not null)
            return cached;

        var jobs = new List<JobDto>();
        var ok = true;

        await Gate.WaitAsync(ct);
        try
        {
            for (var page = 1; page <= MaxPages; page++)
            {
                var url = BuildUrl(q, page);
                using var response = await _http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Himalayas returned {Status} for {Url}", (int)response.StatusCode, url);
                    ok = false;
                    break;
                }

                var data = await response.Content.ReadFromJsonAsync<HimalayasResponse>(ct);
                var batch = data?.Jobs ?? new List<HimalayasJob>();
                foreach (var item in batch)
                {
                    var job = Map(item);
                    if (job is not null) jobs.Add(job);
                }

                if (batch.Count < PageSize) break;
            }
        }
        catch (Exception ex) when ((ex is HttpRequestException or JsonException or TaskCanceledException) && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Himalayas request failed");
            ok = false;
        }
        finally
        {
            Gate.Release();
        }

        jobs = jobs.GroupBy(j => j.Id).Select(g => g.First()).ToList();

        // cache for an hour; after a failure, only briefly so we don't hammer the API
        _cache.Set(cacheKey, jobs, ok ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(2));
        return jobs;
    }

    private static string BuildUrl(string q, int page)
    {
        var url = $"jobs/api/search?sort={(q.Length == 0 ? "recent" : "relevant")}&page={page}";
        if (q.Length > 0) url += $"&q={Uri.EscapeDataString(q)}";
        return url;
    }

    private static JobDto? Map(HimalayasJob j)
    {
        if (string.IsNullOrWhiteSpace(j.Title) || string.IsNullOrWhiteSpace(j.ApplicationLink)) return null;

        // the terms ask us to drop expired jobs
        if (j.ExpiryDate is > 0 && DateTimeOffset.FromUnixTimeSeconds((long)j.ExpiryDate.Value) < DateTimeOffset.UtcNow)
            return null;

        var restrictions = JsonText.ReadStrings(j.LocationRestrictions);

        var tags = new List<string>();
        tags.AddRange(j.Seniority ?? new List<string>());
        tags.AddRange(j.ParentCategories ?? new List<string>());
        tags.AddRange((j.Categories ?? new List<string>()).Select(c => c.Replace('-', ' ')));

        return new JobDto
        {
            Id = $"himalayas-{j.Guid ?? j.ApplicationLink}",
            Title = j.Title.Trim(),
            Company = j.CompanyName?.Trim() ?? "",
            CompanyLogo = string.IsNullOrWhiteSpace(j.CompanyLogo) ? null : j.CompanyLogo,
            Location = restrictions.Count == 0 ? "Worldwide" : string.Join(", ", restrictions),
            Url = j.ApplicationLink, // required by Himalayas for every Apply action; keep unchanged
            Tags = tags.Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList(),
            PostedAt = j.PubDate is > 0 ? DateTimeOffset.FromUnixTimeSeconds((long)j.PubDate.Value) : null,
            Salary = JobFormat.Salary(j.MinSalary, j.MaxSalary, j.Currency, j.SalaryPeriod),
            Description = TextCleaner.ToPlainText(j.Description ?? j.Excerpt, 3000),
            Source = "Himalayas"
        };
    }
}
