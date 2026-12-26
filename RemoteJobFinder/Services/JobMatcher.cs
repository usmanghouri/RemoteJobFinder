using System.Text.RegularExpressions;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class JobMatcher
{
    private const int MinScore = 25;

    private static readonly HashSet<string> GenericWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "developer", "developers", "engineer", "engineers", "software", "remote", "senior", "junior",
        "mid", "level", "job", "jobs", "position", "role", "the", "a", "an", "and", "or", "of", "for",
        "with", "in", "to", "i", "am", "looking", "searching"
    };

    private static readonly string[] LevelNames = { "junior", "mid", "senior", "lead" };

    private static readonly string[] EuropeAliases =
        { "europe", "emea", "eu", "uk", "united kingdom", "germany", "france", "spain", "netherlands", "ireland", "portugal", "poland" };
    private static readonly string[] UsaAliases = { "usa", "us", "united states", "americas", "north america" };
    private static readonly string[] AsiaAliases = { "asia", "apac", "asia-pacific" };

    private static readonly Dictionary<string, string[]> RegionAliases = new()
    {
        ["europe"] = EuropeAliases,
        ["eu"] = EuropeAliases,
        ["usa"] = UsaAliases,
        ["us"] = UsaAliases,
        ["asia"] = AsiaAliases
    };

    private static readonly Regex YearsRegex = new(
        @"(\d{1,2})\s*\+?\s*(?:-\s*\d{1,2}\s*)?(?:years?|yrs?)(?:\s+of)?\s+(?:[\w\-/]+\s+){0,3}?experience",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // ---------- public API ----------

    public List<string> BuildSearchTerms(JobFilters f)
    {
        var terms = new List<string>();

        foreach (var role in f.Roles)
        {
            foreach (var token in Normalize(role).Split(new[] { ' ', ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = token.Trim('-');
                if (t.Length >= 2 && !GenericWords.Contains(t)) terms.Add(t);
            }
        }

        terms.AddRange(f.Skills.Select(Normalize));
        terms.AddRange(f.Keywords.Select(Normalize));

        return terms.Where(t => t.Length >= 2).Distinct().ToList();
    }

    public (List<JobMatch> Matches, int Total) Match(
        IEnumerable<JobDto> jobs, JobFilters f, CandidateProfile? profile, int maxResults)
    {
        var terms = BuildSearchTerms(f);
        var roles = f.Roles.Select(Normalize).Where(r => r.Length > 0).ToList();
        var exclude = f.Exclude.Select(Normalize).Where(x => x.Length > 1).ToList();

        var profileSkills = (profile?.Skills ?? new List<string>())
            .Select(s => (Original: s.Trim(), Norm: Normalize(s)))
            .Where(s => s.Norm.Length > 1)
            .DistinctBy(s => s.Norm)
            .ToList();
        var hasProfile = profileSkills.Count > 0;

        var targetLevel = LevelIndex(f.Level) ?? LevelIndex(profile?.Level);
        var matches = new List<JobMatch>();

        foreach (var job in jobs)
        {
            if (f.SalaryRequired && string.IsNullOrWhiteSpace(job.Salary)) continue;
            if (!RegionOk(job.Location, f.Region)) continue;

            var title = Normalize(job.Title);
            var tags = Normalize(string.Join(" ", job.Tags));
            var desc = Normalize(job.Description);

            if (exclude.Any(x => ContainsTerm(title, x) || ContainsTerm(tags, x))) continue;

            // 1) relevance to the search terms
            var titleHits = new List<string>();
            var tagHits = new List<string>();
            double relevance;

            if (terms.Count == 0)
            {
                relevance = 0.5;
            }
            else
            {
                var scores = new List<double>();
                foreach (var term in terms)
                {
                    double s = 0;
                    if (ContainsTerm(title, term)) { s = 1.0; titleHits.Add(term); }
                    else if (ContainsTerm(tags, term)) { s = 0.7; tagHits.Add(term); }
                    else if (ContainsTerm(desc, term)) s = 0.4;
                    scores.Add(s);
                }

                if (scores.Max() == 0) continue;   // nothing in this job matches the search

                relevance = 0.6 * scores.Max() + 0.4 * scores.Average();
                if (roles.Any(r => RoleInTitle(r, title)))
                    relevance = Math.Min(1.0, relevance + 0.15);
            }

            // 2) overlap with the CV skills
            var text = $"{title} {tags} {desc}";
            var matchedSkills = profileSkills
                .Where(s => ContainsTerm(text, s.Norm))
                .Select(s => s.Original)
                .ToList();

            if (hasProfile && terms.Count == 0 && matchedSkills.Count == 0) continue;

            var skillFit = hasProfile
                ? Math.Min(1.0, matchedSkills.Count / (double)Math.Clamp(profileSkills.Count, 3, 6))
                : 0;

            // 3) level / experience fit (a soft signal, never a hard filter)
            var years = RequiredYears(job.Description);
            var (levelFit, levelReason) = LevelFit(targetLevel, title, years, profile?.YearsExperience);

            var score = hasProfile
                ? 50 * relevance + 30 * skillFit + 20 * levelFit
                : 80 * relevance + 20 * levelFit;

            var rounded = (int)Math.Round(score);
            if (rounded < MinScore) continue;

            var reasons = new List<string>();
            if (titleHits.Count > 0) reasons.Add($"Title matches: {string.Join(", ", titleHits)}");
            if (tagHits.Count > 0) reasons.Add($"Tagged: {string.Join(", ", tagHits)}");
            if (matchedSkills.Count > 0) reasons.Add($"Matches your skills: {string.Join(", ", matchedSkills.Take(6))}");
            if (levelReason is not null) reasons.Add(levelReason);
            if (!string.IsNullOrWhiteSpace(f.Region) && IsWorldwide(job.Location)) reasons.Add("Open worldwide");

            matches.Add(new JobMatch { Job = job, MatchScore = rounded, Reasons = reasons.Take(4).ToList() });
        }

        var ordered = matches
            .OrderByDescending(m => m.MatchScore)
            .ThenByDescending(m => m.Job.PostedAt ?? DateTimeOffset.MinValue)
            .ToList();

        return (ordered.Take(maxResults).ToList(), ordered.Count);
    }

    // ---------- helpers ----------

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var t = text.Trim().ToLowerInvariant();
        t = Regex.Replace(t, @"\bdot\s?net\b", ".net");
        t = Regex.Replace(t, @"\bfull[\s-]?stack\b", "fullstack");
        t = Regex.Replace(t, @"\bfront[\s-]?end\b", "frontend");
        t = Regex.Replace(t, @"\bback[\s-]?end\b", "backend");
        t = t.Replace("csharp", "c#").Replace("nodejs", "node.js").Replace("reactjs", "react");
        return t;
    }

    // Word-boundary search that also works for terms like ".net" and "c#".
    private static bool ContainsTerm(string text, string term)
    {
        if (term.Length == 0 || text.Length == 0) return false;

        var idx = 0;
        while ((idx = text.IndexOf(term, idx, StringComparison.Ordinal)) >= 0)
        {
            var before = idx - 1;
            var after = idx + term.Length;

            var leftOk = !char.IsLetterOrDigit(term[0]) || before < 0 || !char.IsLetterOrDigit(text[before]);
            var rightOk = !char.IsLetterOrDigit(term[^1]) || after >= text.Length || !char.IsLetterOrDigit(text[after]);

            if (leftOk && rightOk) return true;
            idx++;
        }
        return false;
    }

    private static bool RoleInTitle(string role, string title)
    {
        if (ContainsTerm(title, role)) return true;

        var core = role.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2 && !GenericWords.Contains(t))
            .ToList();

        return core.Count > 0 && core.All(t => ContainsTerm(title, t));
    }

    private static int? LevelIndex(string? level) => level?.ToLowerInvariant() switch
    {
        "junior" => 0,
        "mid" => 1,
        "senior" => 2,
        "lead" => 3,
        _ => null
    };

    private static int? LevelFromTitle(string title)
    {
        if (Regex.IsMatch(title, @"\b(lead|principal|staff|head of)\b")) return 3;
        if (Regex.IsMatch(title, @"\b(senior|sr)\b")) return 2;
        if (Regex.IsMatch(title, @"\b(junior|jr|entry[- ]level|graduate|intern|trainee)\b")) return 0;
        if (Regex.IsMatch(title, @"\b(mid|mid-level|mid level|intermediate)\b")) return 1;
        return null;
    }

    private static int LevelFromYears(int years) => years <= 1 ? 0 : years <= 4 ? 1 : years <= 7 ? 2 : 3;

    private static int? RequiredYears(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;

        var values = YearsRegex.Matches(description)
            .Select(m => int.Parse(m.Groups[1].Value))
            .Where(v => v is >= 1 and <= 20)
            .ToList();

        return values.Count == 0 ? null : values.Max();
    }

    private static (double Fit, string? Reason) LevelFit(int? target, string title, int? years, double? profileYears)
    {
        if (target is null) return (0.6, null);

        var titleLevel = LevelFromTitle(title);
        int? yearsLevel = years is null ? null : LevelFromYears(years.Value);
        var jobLevel = titleLevel ?? yearsLevel;
        if (jobLevel is null) return (0.6, null);   // most postings give no level: neutral

        var diff = Math.Abs(jobLevel.Value - target.Value);
        var fit = diff == 0 ? 1.0 : diff == 1 ? 0.5 : 0.1;
        if (titleLevel is null) fit = 0.6 + (fit - 0.6) * 0.7;   // inferred from years only: weaker signal

        var reason = $"Looks {LevelNames[jobLevel.Value]}-level" + (years is not null ? $" (asks for {years}+ years)" : "");

        if (profileYears is not null && years is not null && years > profileYears + 1)
        {
            fit *= 0.6;
            reason = $"Asks for {years}+ years; your CV shows about {profileYears:0.#}";
        }

        return (fit, reason);
    }

    private static bool IsWorldwide(string location)
    {
        var loc = location.ToLowerInvariant();
        return loc.Contains("worldwide") || loc.Contains("anywhere") || loc.Contains("global");
    }

    private static bool RegionOk(string location, string? region)
    {
        if (string.IsNullOrWhiteSpace(region)) return true;
        if (IsWorldwide(location)) return true;

        var r = region.Trim().ToLowerInvariant();
        if (r == "worldwide") return false;   // only worldwide jobs wanted

        var loc = location.ToLowerInvariant();
        var aliases = RegionAliases.TryGetValue(r, out var a) ? a : new[] { r };
        return aliases.Any(x => ContainsTerm(loc, x));
    }
}