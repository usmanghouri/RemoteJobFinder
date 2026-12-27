using System.Text.Json;
using System.Text.Json.Serialization;

namespace RemoteJobFinder.Models;

// ---------- Himalayas ----------
public class HimalayasResponse
{
    [JsonPropertyName("jobs")]
    public List<HimalayasJob> Jobs { get; set; } = new();
}

public class HimalayasJob
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("excerpt")]
    public string? Excerpt { get; set; }

    [JsonPropertyName("companyName")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("companyLogo")]
    public string? CompanyLogo { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("minSalary")]
    public double? MinSalary { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("maxSalary")]
    public double? MaxSalary { get; set; }

    [JsonPropertyName("salaryPeriod")]
    public string? SalaryPeriod { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }

    [JsonPropertyName("seniority")]
    public List<string>? Seniority { get; set; }

    [JsonPropertyName("locationRestrictions")]
    public JsonElement LocationRestrictions { get; set; }

    [JsonPropertyName("categories")]
    public List<string>? Categories { get; set; }

    [JsonPropertyName("parentCategories")]
    public List<string>? ParentCategories { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("pubDate")]
    public double? PubDate { get; set; } // unix seconds

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("expiryDate")]
    public double? ExpiryDate { get; set; } // unix seconds

    [JsonPropertyName("applicationLink")]
    public string? ApplicationLink { get; set; }

    [JsonPropertyName("guid")]
    public string? Guid { get; set; }
}

// ---------- Jobicy ----------
public class JobicyResponse
{
    [JsonPropertyName("jobs")]
    public List<JobicyJob> Jobs { get; set; } = new();
}

public class JobicyJob
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("jobTitle")]
    public string? JobTitle { get; set; }

    [JsonPropertyName("companyName")]
    public string? CompanyName { get; set; }

    [JsonPropertyName("companyLogo")]
    public string? CompanyLogo { get; set; }

    // documented as arrays or strings; JsonElement lets us accept either
    [JsonPropertyName("jobIndustry")]
    public JsonElement JobIndustry { get; set; }

    [JsonPropertyName("jobType")]
    public JsonElement JobType { get; set; }

    [JsonPropertyName("jobGeo")]
    public JsonElement JobGeo { get; set; }

    [JsonPropertyName("jobLevel")]
    public string? JobLevel { get; set; }

    [JsonPropertyName("jobExcerpt")]
    public string? JobExcerpt { get; set; }

    [JsonPropertyName("jobDescription")]
    public string? JobDescription { get; set; }

    [JsonPropertyName("pubDate")]
    public string? PubDate { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("salaryMin")]
    public double? SalaryMin { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    [JsonPropertyName("salaryMax")]
    public double? SalaryMax { get; set; }

    [JsonPropertyName("salaryCurrency")]
    public string? SalaryCurrency { get; set; }

    [JsonPropertyName("salaryPeriod")]
    public string? SalaryPeriod { get; set; }
}
