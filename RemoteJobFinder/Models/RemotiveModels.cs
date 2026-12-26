using System.Text.Json.Serialization;

namespace RemoteJobFinder.Models;

public class RemotiveResponse
{
    [JsonPropertyName("jobs")]
    public List<RemotiveJob> Jobs { get; set; } = new();
}

public class RemotiveJob
{
    [JsonPropertyName("id")] public long Id { get; set; }
    [JsonPropertyName("url")] public string Url { get; set; } = "";
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("company_name")] public string CompanyName { get; set; } = "";
    [JsonPropertyName("company_logo")] public string? CompanyLogo { get; set; }
    [JsonPropertyName("tags")] public List<string>? Tags { get; set; }
    [JsonPropertyName("publication_date")] public string? PublicationDate { get; set; }
    [JsonPropertyName("candidate_required_location")] public string? CandidateRequiredLocation { get; set; }
    [JsonPropertyName("salary")] public string? Salary { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
}