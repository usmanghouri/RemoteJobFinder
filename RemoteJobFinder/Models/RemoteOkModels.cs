using System.Text.Json.Serialization;

namespace RemoteJobFinder.Models;

public class RemoteOkJob
{
    [JsonPropertyName("date")] public string? Date { get; set; }
    [JsonPropertyName("company")] public string? Company { get; set; }
    [JsonPropertyName("company_logo")] public string? CompanyLogo { get; set; }
    [JsonPropertyName("position")] public string? Position { get; set; }
    [JsonPropertyName("tags")] public List<string>? Tags { get; set; }
    [JsonPropertyName("location")] public string? Location { get; set; }
    [JsonPropertyName("salary_min")] public int? SalaryMin { get; set; }
    [JsonPropertyName("salary_max")] public int? SalaryMax { get; set; }
    [JsonPropertyName("url")] public string? Url { get; set; }
}