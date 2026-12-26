using System.ComponentModel.DataAnnotations;

namespace RemoteJobFinder.Models;

public class JobFilters
{
    public List<string> Roles { get; set; } = new();        // e.g. ".net developer"
    [RegularExpression("^(junior|mid|senior|lead)$")]
    public string? Level { get; set; }
    public List<string> Skills { get; set; } = new();       // e.g. "c#", "asp.net core"
    public List<string> Keywords { get; set; } = new();
    public List<string> Exclude { get; set; } = new();      // e.g. "php"
    [MaxLength(40)] public string? Region { get; set; }     // "worldwide", "europe", "usa", ...
    public bool SalaryRequired { get; set; }
}

public class CandidateProfile
{
    public List<string> Skills { get; set; } = new();
    public List<string> Titles { get; set; } = new();
    [Range(0, 50)] public double? YearsExperience { get; set; }
    [RegularExpression("^(junior|mid|senior|lead)$")]
    public string? Level { get; set; }
}

public class JobMatchRequest
{
    public JobFilters Filters { get; set; } = new();
    public CandidateProfile? Profile { get; set; }
    [Range(1, 50)] public int MaxResults { get; set; } = 20;
}

public class JobMatch
{
    public JobDto Job { get; set; } = new();
    public int MatchScore { get; set; }                     // 0-100
    public List<string> Reasons { get; set; } = new();
}

public class JobMatchResponse
{
    public List<string> SearchTerms { get; set; } = new();
    public int TotalMatches { get; set; }
    public List<JobMatch> Jobs { get; set; } = new();
}