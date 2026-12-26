using RemoteJobFinder.Models;

namespace RemoteJobFinder.Api.Services;

public class JobAggregator
{
    private readonly IEnumerable<IJobProvider> _providers;

    public JobAggregator(IEnumerable<IJobProvider> providers) => _providers = providers;

    public async Task<List<JobDto>> SearchAsync(string? query, string? category, CancellationToken ct)
    {
        var results = await Task.WhenAll(_providers.Select(p => p.GetJobsAsync(query, category, ct)));

        return results
            .SelectMany(r => r)
            .OrderByDescending(j => j.PostedAt ?? DateTimeOffset.MinValue)
            .Take(100)
            .ToList();
    }
}