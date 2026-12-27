using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Caching.Memory;
using RemoteJobFinder.Api.Services;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class WeWorkRemotelyService : IJobProvider
{
    private const string CacheKey = "wwr:all";

    // add more category feeds here if you want other kinds of jobs
    private static readonly string[] Feeds =
    {
        "remote-full-stack-programming-jobs",
        "remote-back-end-programming-jobs",
        "remote-front-end-programming-jobs",
        "remote-devops-sysadmin-jobs"
    };

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<WeWorkRemotelyService> _logger;

    public WeWorkRemotelyService(HttpClient http, IMemoryCache cache, ILogger<WeWorkRemotelyService> logger)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct)
    {
        // WWR's categories differ from Remotive's, so skip it when one is chosen
        if (!string.IsNullOrWhiteSpace(category)) return new List<JobDto>();

        var all = await GetAllAsync(ct);
        return string.IsNullOrWhiteSpace(query)
            ? all
            : all.Where(j => JobTextFilter.Matches(j, query)).ToList();
    }

    private async Task<List<JobDto>> GetAllAsync(CancellationToken ct)
    {
        if (_cache.TryGetValue(CacheKey, out List<JobDto>? cached) && cached is not null)
            return cached;

        var results = await Task.WhenAll(Feeds.Select(f => FetchFeedAsync(f, ct)));
        var jobs = results
            .SelectMany(r => r.Jobs)
            .GroupBy(j => j.Id)
            .Select(g => g.First())
            .ToList();

        var anyOk = results.Any(r => r.Ok);
        _cache.Set(CacheKey, jobs, anyOk ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(2));
        return jobs;
    }

    private async Task<(List<JobDto> Jobs, bool Ok)> FetchFeedAsync(string slug, CancellationToken ct)
    {
        var jobs = new List<JobDto>();
        try
        {
            using var response = await _http.GetAsync($"categories/{slug}.rss", ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("We Work Remotely returned {Status} for {Slug}", (int)response.StatusCode, slug);
                return (jobs, false);
            }

            var xml = await response.Content.ReadAsStringAsync(ct);
            var doc = XDocument.Parse(xml);

            foreach (var item in doc.Descendants("item"))
            {
                var job = Map(item);
                if (job is not null) jobs.Add(job);
            }

            return (jobs, true);
        }
        catch (Exception ex) when ((ex is HttpRequestException or XmlException or TaskCanceledException) && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "We Work Remotely feed {Slug} failed", slug);
            return (jobs, false);
        }
    }

    private static string? Text(XElement item, string name) => item.Element(name)?.Value.Trim();

    private static JobDto? Map(XElement item)
    {
        // the title looks like "Company: Job title"
        var raw = Text(item, "title") ?? "";
        var company = "";
        var title = raw;
        var colon = raw.IndexOf(':');
        if (colon > 0)
        {
            company = raw[..colon].Trim();
            title = raw[(colon + 1)..].Trim();
        }

        var link = Text(item, "link");
        if (string.IsNullOrWhiteSpace(link)) link = Text(item, "guid");
        if (title.Length == 0 || string.IsNullOrWhiteSpace(link)) return null;

        // drop expired jobs
        if (DateTimeOffset.TryParse(Text(item, "expires_at"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expires)
            && expires < DateTimeOffset.UtcNow)
            return null;

        var region = Text(item, "region");
        var country = Text(item, "country");
        string location;
        if (!string.IsNullOrWhiteSpace(region) && region.Contains("anywhere", StringComparison.OrdinalIgnoreCase))
        {
            location = "Worldwide";
        }
        else
        {
            var parts = new[] { region, country }.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().ToList();
            location = parts.Count > 0 ? string.Join(", ", parts) : "Not specified";
        }

        var tags = new List<string>();
        var skills = Text(item, "skills");
        if (!string.IsNullOrWhiteSpace(skills))
            tags.AddRange(skills.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        var category = Text(item, "category");
        if (!string.IsNullOrWhiteSpace(category)) tags.Add(category);

        var type = Text(item, "type");
        if (!string.IsNullOrWhiteSpace(type)) tags.Add(type);

        return new JobDto
        {
            Id = $"wwr-{Text(item, "guid") ?? link}",
            Title = title,
            Company = company,
            CompanyLogo = null,
            Location = location,
            Url = link,
            Tags = tags.Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList(),
            PostedAt = DateTimeOffset.TryParse(Text(item, "pubDate"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var posted) ? posted : null,
            Salary = null, // WWR's feed has no salary field
            Description = TextCleaner.ToPlainText(Text(item, "description"), 3000),
            Source = "We Work Remotely"
        };
    }
}
