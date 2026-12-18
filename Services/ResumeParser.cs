using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ResumeJobMatcher.Interfaces;

namespace ResumeJobMatcher.Services;

/// <summary>Heuristic parser: finds name, sections (skills/education/experience/projects) and years of experience.</summary>
public class ResumeParser : IResumeParser
{
    private static readonly Dictionary<string, string> HeadingMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["skills"] = "skills", ["technical skills"] = "skills", ["key skills"] = "skills", ["core competencies"] = "skills",
        ["skills & tools"] = "skills", ["tech stack"] = "skills", ["technologies"] = "skills",
        ["education"] = "education", ["academic background"] = "education", ["academics"] = "education",
        ["educational qualifications"] = "education", ["qualifications"] = "education", ["academic qualifications"] = "education",
        ["experience"] = "experience", ["work experience"] = "experience", ["professional experience"] = "experience",
        ["employment history"] = "experience", ["internship"] = "experience", ["internships"] = "experience",
        ["projects"] = "projects", ["academic projects"] = "projects", ["personal projects"] = "projects", ["key projects"] = "projects"
    };

    private static readonly HashSet<string> OtherHeadings = new(StringComparer.OrdinalIgnoreCase)
    {
        "summary", "professional summary", "objective", "career objective", "profile", "certifications", "certificates",
        "achievements", "awards", "interests", "hobbies", "languages", "references", "declaration", "personal details",
        "contact", "extracurricular activities"
    };

    public ParsedResume Parse(string text, string fallbackName)
    {
        text ??= string.Empty;
        var lines = text.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

        var sections = new Dictionary<string, StringBuilder>
        {
            ["skills"] = new(), ["education"] = new(), ["experience"] = new(), ["projects"] = new()
        };

        string? current = null;
        foreach (var line in lines)
        {
            var key = line.TrimEnd(':').Trim();
            if (key.Length <= 40)
            {
                if (HeadingMap.TryGetValue(key, out var sec)) { current = sec; continue; }
                if (OtherHeadings.Contains(key)) { current = null; continue; }
            }
            if (current != null) sections[current].AppendLine(line);
        }

        return new ParsedResume(
            DetectName(lines, fallbackName),
            ExtractSkills(text, sections["skills"].ToString()),
            sections["education"].ToString().Trim(),
            sections["experience"].ToString().Trim(),
            sections["projects"].ToString().Trim(),
            DetectExperienceYears(text, sections["experience"].ToString()));
    }

    private static string DetectName(List<string> lines, string fallback)
    {
        foreach (var line in lines.Take(6))
        {
            if (line.Contains('@') || line.Any(char.IsDigit)) continue;
            if (!Regex.IsMatch(line, @"^[A-Za-z][A-Za-z\.\-' ]{2,40}$")) continue;
            if (HeadingMap.ContainsKey(line) || OtherHeadings.Contains(line)) continue;
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length is < 2 or > 4) continue;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(line.ToLowerInvariant());
        }
        var cleaned = Regex.Replace(fallback ?? string.Empty, @"[_\-]+", " ").Trim();
        return string.IsNullOrEmpty(cleaned) ? "Unknown Candidate" : cleaned;
    }

    private static string ExtractSkills(string fullText, string skillsSection)
    {
        var skills = new List<string>();

        foreach (var rawLine in skillsSection.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            var colon = line.IndexOf(':');
            if (colon >= 0) line = line[(colon + 1)..];   // "Languages: C, C#" -> "C, C#"
            skills.AddRange(TextUtils.SplitList(line).Where(s => s.Length <= 30));
        }

        skills.AddRange(SkillCatalog.All.Where(s => TextUtils.ContainsTerm(fullText, s)));

        return string.Join(", ", skills.Distinct(StringComparer.OrdinalIgnoreCase).Take(60));
    }

    private static int DetectExperienceYears(string fullText, string experienceSection)
    {
        var years = 0;
        foreach (Match m in Regex.Matches(fullText, @"(\d{1,2})\+?\s*(?:years?|yrs?)", RegexOptions.IgnoreCase))
            years = Math.Max(years, int.Parse(m.Groups[1].Value));
        if (years > 0) return Math.Min(years, 40);

        // Fallback: add up "2019 - 2022" / "2021 - Present" ranges inside the experience section.
        var nowYear = DateTime.UtcNow.Year;
        var total = 0;
        foreach (Match m in Regex.Matches(experienceSection,
                     @"\b((?:19|20)\d{2})\s*(?:-|–|—|to)\s*((?:19|20)\d{2}|present|current|now)\b", RegexOptions.IgnoreCase))
        {
            var start = int.Parse(m.Groups[1].Value);
            var endText = m.Groups[2].Value;
            var end = int.TryParse(endText, out var e) ? e : nowYear;
            total += Math.Max(0, end - start);
        }
        return Math.Min(total, 40);
    }
}
