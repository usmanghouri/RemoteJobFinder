using System.ComponentModel.DataAnnotations;

namespace RemoteJobFinder.Models;

public class ChatTurn
{
    [Required, RegularExpression("^(user|assistant)$")]
    public string Role { get; set; } = "";

    [Required, MaxLength(1500)]
    public string Text { get; set; } = "";
}

public class ChatRequest
{
    [Required, MinLength(2), MaxLength(500)]
    public string Message { get; set; } = "";

    [MaxLength(20)]
    public List<ChatTurn> History { get; set; } = new();

    public JobFilters? Filters { get; set; }          // filters from the previous turn
    public CandidateProfile? Profile { get; set; }    // from the CV (Step D), may be null
}

public class ChatResponse
{
    public string Reply { get; set; } = "";
    public JobFilters Filters { get; set; } = new();
    public List<JobMatch> Jobs { get; set; } = new();
    public int TotalMatches { get; set; }
    public List<string> Suggestions { get; set; } = new();
    public bool Searched { get; set; }
}

// The shape the AI is asked to return (never sent to Angular as is)
public class AiIntent
{
    public string Intent { get; set; } = "search";    // "search" or "other"
    public string? Reply { get; set; }
    public List<string>? Roles { get; set; }
    public string? Level { get; set; }
    public List<string>? Skills { get; set; }
    public List<string>? Keywords { get; set; }
    public List<string>? Exclude { get; set; }
    public string? Region { get; set; }
    public bool SalaryRequired { get; set; }
}