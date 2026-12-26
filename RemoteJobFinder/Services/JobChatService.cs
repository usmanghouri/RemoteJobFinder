using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class JobChatService
{
    private const int MaxJobs = 10;

    private static readonly string[] Starters =
    {
        "Mid-level .NET developer",
        "Senior Angular developer",
        "Junior full-stack developer"
    };

    private readonly JobIntentService _intent;
    private readonly JobCatalog _catalog;
    private readonly JobMatcher _matcher;

    public JobChatService(JobIntentService intent, JobCatalog catalog, JobMatcher matcher)
    {
        _intent = intent;
        _catalog = catalog;
        _matcher = matcher;
    }

    public async Task<ChatResponse> HandleAsync(ChatRequest req, CancellationToken ct)
    {
        var previous = Sanitize(req.Filters ?? new JobFilters());
        var profile = SanitizeProfile(req.Profile);
        var hasProfile = profile is not null && profile.Skills.Count > 0;
        var history = req.History.TakeLast(6).ToList();

        var intent = await _intent.ParseAsync(req.Message.Trim(), history, previous, ct);

        if (intent.Intent == "other")
        {
            var reply = string.IsNullOrWhiteSpace(intent.Reply)
                ? "I can help you find remote jobs. Tell me the role, level and skills you want, for example \"mid level .NET developer\"."
                : Shorten(intent.Reply, 300);

            return new ChatResponse { Reply = reply, Filters = previous, Suggestions = Starters.ToList() };
        }

        var filters = Sanitize(new JobFilters
        {
            Roles = intent.Roles ?? new List<string>(),
            Level = intent.Level,
            Skills = intent.Skills ?? new List<string>(),
            Keywords = intent.Keywords ?? new List<string>(),
            Exclude = intent.Exclude ?? new List<string>(),
            Region = intent.Region,
            SalaryRequired = intent.SalaryRequired
        });

        var hasSearch = filters.Roles.Count + filters.Skills.Count + filters.Keywords.Count > 0;

        if (!hasSearch && !hasProfile)
        {
            return new ChatResponse
            {
                Reply = "What kind of job are you looking for? Tell me a role, and optionally a level or skills, for example \"mid level .NET developer\".",
                Filters = previous,
                Suggestions = Starters.ToList()
            };
        }

        var terms = _matcher.BuildSearchTerms(filters);
        var retrievalTerms = terms.Count > 0
            ? terms
            : profile!.Skills.Select(s => s.ToLowerInvariant()).ToList();

        var candidates = await _catalog.GetCandidatesAsync(retrievalTerms.Take(3), ct);
        var (matches, total) = _matcher.Match(candidates, filters, profile, MaxJobs);

        return new ChatResponse
        {
            Reply = BuildReply(filters, total, matches.Count, hasProfile),
            Filters = filters,
            Jobs = matches,
            TotalMatches = total,
            Suggestions = BuildSuggestions(filters, total),
            Searched = true
        };
    }

    // ---------- reply text (built from real data, not by the AI) ----------

    private static string BuildReply(JobFilters f, int total, int shown, bool hasProfile)
    {
        var desc = Describe(f);

        if (total == 0)
        {
            return $"I couldn't find remote jobs for {desc}. Try a broader role, remove the level, region or salary filter, or search by a skill such as \"c#\".";
        }

        var noun = total == 1 ? "job" : "jobs";
        var reply = total == shown
            ? $"I found {total} {noun} for {desc}."
            : $"I found {total} {noun} for {desc}. Here are the top {shown}.";

        if (hasProfile) reply += " They are ranked using the skills from your CV.";
        if (total <= 3) reply += " Only two job sources are searched, so narrow searches return few results.";

        return reply;
    }

    private static string Describe(JobFilters f)
    {
        var role = f.Roles.Count > 0
            ? string.Join(" / ", f.Roles)
            : f.Skills.Count > 0 ? string.Join(", ", f.Skills.Take(3)) + " jobs" : "your profile";

        var text = f.Level is null ? role : $"{f.Level}-level {role}";

        if (f.Roles.Count > 0 && f.Skills.Count > 0)
            text += $" ({string.Join(", ", f.Skills.Take(4))})";

        if (!string.IsNullOrWhiteSpace(f.Region)) text += $", region: {f.Region}";
        if (f.SalaryRequired) text += ", salary shown";
        if (f.Exclude.Count > 0) text += $", without {string.Join(", ", f.Exclude)}";

        return text;
    }

    private static List<string> BuildSuggestions(JobFilters f, int total)
    {
        var s = new List<string>();

        if (total == 0)
        {
            if (f.Level is not null) s.Add("Show all levels");
            if (!string.IsNullOrWhiteSpace(f.Region)) s.Add("Include jobs from any region");
            if (f.SalaryRequired) s.Add("Include jobs without a salary");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(f.Region)) s.Add("Only worldwide jobs");
            if (f.Level != "senior") s.Add("Show senior roles");
            if (!f.SalaryRequired) s.Add("Only jobs that show a salary");
        }

        return s.Take(3).ToList();
    }

    // ---------- cleaning ----------

    private static JobFilters Sanitize(JobFilters f)
    {
        f.Roles = InputCleaner.CleanList(f.Roles, 3);
        f.Skills = InputCleaner.CleanList(f.Skills, 8);
        f.Keywords = InputCleaner.CleanList(f.Keywords, 8);
        f.Exclude = InputCleaner.CleanList(f.Exclude, 8);

        f.Region = string.IsNullOrWhiteSpace(f.Region) ? null : f.Region.Trim().ToLowerInvariant();
        if (f.Region is { Length: > 40 }) f.Region = null;

        return f;
    }

    private static CandidateProfile? SanitizeProfile(CandidateProfile? p)
    {
        if (p is null) return null;
        p.Skills = InputCleaner.CleanList(p.Skills, 30);
        p.Titles = InputCleaner.CleanList(p.Titles, 10);
        return p;
    }

    private static string Shorten(string text, int max) =>
        text.Length <= max ? text.Trim() : text[..max].Trim() + "...";
}