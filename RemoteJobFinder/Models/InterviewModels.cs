using System.ComponentModel.DataAnnotations;

namespace RemoteJobFinder.Models;

public class InterviewTurn
{
    [Required, RegularExpression("^(interviewer|candidate)$")]
    public string Speaker { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Text { get; set; } = "";
}

public class InterviewNextRequest
{
    [Required, MaxLength(100)] public string Role { get; set; } = "";

    [RegularExpression("^(junior|mid|senior)$")]
    public string? Level { get; set; }

    [MaxLength(12000)] public string? CvText { get; set; }

    public List<InterviewTurn> History { get; set; } = new();
}

public class InterviewNextResponse
{
    public string? Question { get; set; }
    public int QuestionNumber { get; set; }
    public int TotalQuestions { get; set; }
    public bool Finished { get; set; }
}

public class InterviewReportRequest
{
    [Required, MaxLength(100)] public string Role { get; set; } = "";

    [RegularExpression("^(junior|mid|senior)$")]
    public string? Level { get; set; }

    public List<InterviewTurn> History { get; set; } = new();
}

public class InterviewQuestionFeedback
{
    public int Number { get; set; }
    [MaxLength(1000)] public string Question { get; set; } = "";
    [MaxLength(2000)] public string Answer { get; set; } = "";
    public int Score { get; set; }                       // 0-10
    [MaxLength(1000)] public string Feedback { get; set; } = "";
    [MaxLength(1000)] public string Tip { get; set; } = "";
}

public class InterviewReport
{
    [MaxLength(100)] public string Role { get; set; } = "";
    [MaxLength(20)] public string Level { get; set; } = "junior";
    public int Score { get; set; }                       // 0-100, computed by our server
    [MaxLength(2000)] public string Summary { get; set; } = "";
    public List<string> Strengths { get; set; } = new();
    public List<string> Improvements { get; set; } = new();
    public List<InterviewQuestionFeedback> Questions { get; set; } = new();
    public DateTimeOffset GeneratedAt { get; set; }
}

// Shapes the AI is asked to return (not sent to Angular)
public class AiInterviewReport
{
    public string Summary { get; set; } = "";
    public List<string> Strengths { get; set; } = new();
    public List<string> Improvements { get; set; } = new();
    public List<AiInterviewAnswer> Answers { get; set; } = new();
}

public class AiInterviewAnswer
{
    public int Number { get; set; }
    public double Score { get; set; }
    public string? Feedback { get; set; }
    public string? Tip { get; set; }
}