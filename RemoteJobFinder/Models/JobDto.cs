namespace RemoteJobFinder.Models;

public class JobDto
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Company { get; set; } = "";
    public string? CompanyLogo { get; set; }
    public string Location { get; set; } = "";
    public string Url { get; set; } = "";
    public List<string> Tags { get; set; } = new();
    public DateTimeOffset? PostedAt { get; set; }
    public string? Salary { get; set; }
    public string Source { get; set; } = "";
    public string Description { get; set; } = "";
}