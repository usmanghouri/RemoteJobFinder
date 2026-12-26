using System.ComponentModel.DataAnnotations;

namespace RemoteJobFinder.Models;

public class CoverLetterRequest
{
    [Required, MaxLength(200)] public string JobTitle { get; set; } = "";
    [Required, MaxLength(200)] public string Company { get; set; } = "";
    [Required, MaxLength(6000)] public string JobDescription { get; set; } = "";
    [Required, MinLength(50), MaxLength(12000)] public string CvText { get; set; } = "";

    [RegularExpression("^(professional|friendly|confident)$")]
    public string? Tone { get; set; }
}

public class CoverLetterResponse
{
    public string CoverLetter { get; set; } = "";
}