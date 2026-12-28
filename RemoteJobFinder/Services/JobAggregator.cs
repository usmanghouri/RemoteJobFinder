using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

namespace RemoteJobFinder.Api.Services;

public class JobAggregator
{
    private readonly IEnumerable<IJobProvider> _providers;

    public JobAggregator(IEnumerable<IJobProvider> providers) => _providers = providers;

    public async Task<List<JobDto>> SearchAsync(string? query, string? category, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new List<JobDto>();

        var results = await Task.WhenAll(_providers.Select(p => p.GetJobsAsync(query, category, ct)));

        return results
            .SelectMany(r => r)
            .Where(j => JobTextFilter.Matches(j, query))
            .GroupBy(j => $"{j.Company.Trim().ToLowerInvariant()}|{j.Title.Trim().ToLowerInvariant()}")
            .Select(g => g.First())
            .OrderByDescending(j => j.PostedAt ?? DateTimeOffset.MinValue)
            .Take(100)
            .ToList();
    }
}