using RemoteJobFinder.Models;

namespace RemoteJobFinder.Api.Services;

public interface IJobProvider
{
    Task<List<JobDto>> GetJobsAsync(string? query, string? category, CancellationToken ct);
}