using System.ComponentModel.DataAnnotations;

namespace RemoteJobFinder.Models;

public class CvUploadResponse
{
    public string FileName { get; set; } = "";
    public string Text { get; set; } = "";
    public int Characters { get; set; }
    public bool Truncated { get; set; }
}

public class CvReviewRequest
{
    [Required, MinLength(50), MaxLength(12000)]
    public string CvText { get; set; } = "";

    [MaxLength(100)]
    public string? TargetRole { get; set; }
}

public class CvCategoryScore
{
    public string Name { get; set; } = "";
    public int Score { get; set; }          // 0-10
    public string Comment { get; set; } = "";
}

public class CvReviewResult
{
    public int Score { get; set; }          // 0-100, computed by our server
    public string Summary { get; set; } = "";
    public List<string> Strengths { get; set; } = new();
    public List<string> Improvements { get; set; } = new();
    public List<CvCategoryScore> Categories { get; set; } = new();
}