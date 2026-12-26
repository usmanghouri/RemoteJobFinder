using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileSystemGlobbing;
using RemoteJobFinder.Api.Services;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;
using UglyToad.PdfPig.Content;

namespace RemoteJobFinder.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly JobAggregator _aggregator;
    
    private readonly JobCatalog _catalog;
    private readonly JobMatcher _matcher;

    public JobsController(JobAggregator aggregator, JobCatalog catalog, JobMatcher matcher)
    {
        _aggregator = aggregator;
        _catalog = catalog;
        _matcher = matcher;
    }

    //public JobsController(JobAggregator aggregator) => _aggregator = aggregator;

    [HttpGet]
    public async Task<ActionResult<List<JobDto>>> Get(
        [FromQuery] string? query,
        [FromQuery] string? category,
        CancellationToken ct)
    {
        var jobs = await _aggregator.SearchAsync(query, category, ct);
        return Ok(jobs);
    }
    [HttpPost("match")]
    public async Task<ActionResult<JobMatchResponse>> Match([FromBody] JobMatchRequest request, CancellationToken ct)
    {
        Clean(request);

        var terms = _matcher.BuildSearchTerms(request.Filters);

        // at most 3 terms go to the job sites; everything else is matched locally
        var candidates = await _catalog.GetCandidatesAsync(terms.Take(3), ct);

        var (matches, total) = _matcher.Match(candidates, request.Filters, request.Profile, request.MaxResults);

        return Ok(new JobMatchResponse { SearchTerms = terms, TotalMatches = total, Jobs = matches });
    }

    private static List<string> CleanList(List<string>? items, int max) =>
        (items ?? new List<string>())
            .Select(s => (s ?? "").Trim())
            .Where(s => s.Length is >= 1 and <= 60)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();

    private static void Clean(JobMatchRequest r)
    {
        r.Filters ??= new JobFilters();
        r.Filters.Roles = CleanList(r.Filters.Roles, 5);
        r.Filters.Skills = CleanList(r.Filters.Skills, 10);
        r.Filters.Keywords = CleanList(r.Filters.Keywords, 10);
        r.Filters.Exclude = CleanList(r.Filters.Exclude, 10);

        if (r.Profile is not null)
        {
            r.Profile.Skills = CleanList(r.Profile.Skills, 30);
            r.Profile.Titles = CleanList(r.Profile.Titles, 10);
        }
    }
}