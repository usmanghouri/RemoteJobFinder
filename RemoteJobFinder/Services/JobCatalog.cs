using RemoteJobFinder.Api.Services;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class JobCatalog
{
    private readonly IEnumerable<IJobProvider> _providers;

    public JobCatalog(IEnumerable<IJobProvider> providers) => _providers = providers;

    public async Task<List<JobDto>> GetCandidatesAsync(IEnumerable<string> terms, CancellationToken ct)
    {
        // null means "no filter", plus one search per term
        var queries = new List<string?> { null };
        queries.AddRange(terms.Select(t => (string?)t));

        var tasks = _providers.SelectMany(p => queries.Select(q => p.GetJobsAsync(q, null, ct)));
        var results = await Task.WhenAll(tasks);

        return results
            .SelectMany(r => r)
            .GroupBy(j => $"{j.Company.Trim().ToLowerInvariant()}|{j.Title.Trim().ToLowerInvariant()}")
            .Select(g => g.First())
            .ToList();
    }
}