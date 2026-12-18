using System.Text.RegularExpressions;

namespace ResumeJobMatcher.Services;

public static class TextUtils
{
    private static readonly char[] Separators = { ',', ';', '\n', '\r', '|', '•', '·' };

    public static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the","and","for","with","that","this","from","you","your","are","our","will","have","has","been","their",
        "they","who","able","using","use","used","work","working","into","such","all","any","can","not","per","etc",
        "should","must","may","about","over","other","than","more","also","its","job","role","team","looking",
        "candidate","candidates","strong","good","excellent","knowledge","understanding","ability","skills","skill",
        "experience","years","year","required","preferred","responsible","responsibilities","including","related",
        "degree","field","bachelor","master","build","maintain","develop","develops","developing","new","well","both"
    };

    public static List<string> SplitList(string? value) =>
        (value ?? string.Empty)
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Case-insensitive whole-term search that also works for terms like "C#", "C++" and ".NET".</summary>
    public static bool ContainsTerm(string? text, string term)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(term)) return false;
        term = term.Trim();
        var after = term.Length <= 2 && char.IsLetterOrDigit(term[^1]) ? @"(?![A-Za-z0-9+#])" : @"(?![A-Za-z0-9])";
        var pattern = $@"(?<![A-Za-z0-9]){Regex.Escape(term)}{after}";
        return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <summary>Distinct meaningful keywords (stop words removed) in order of first appearance.</summary>
    public static List<string> Keywords(string? text)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Regex.Matches((text ?? string.Empty).ToLowerInvariant(), @"[a-z][a-z0-9+#.]{2,}"))
        {
            var w = m.Value.TrimEnd('.');
            if (w.Length < 3 || StopWords.Contains(w)) continue;
            if (seen.Add(w)) result.Add(w);
        }
        return result;
    }
}

public static class SkillCatalog
{
    public static readonly string[] All =
    {
        "C#", "C", "C++", "Java", "Python", "JavaScript", "TypeScript", "Go", "Rust", "PHP", "Ruby", "Kotlin", "Swift",
        "ASP.NET Core", "ASP.NET", ".NET", ".NET Core", "Entity Framework Core", "Entity Framework", "LINQ", "Blazor",
        "WPF", "WinForms", "REST API", "Web API", "Swagger", "Postman", "xUnit", "NUnit", "SignalR", "gRPC",
        "SQL Server", "SQL", "MySQL", "PostgreSQL", "MongoDB", "SQLite", "Oracle", "Redis", "T-SQL",
        "HTML", "CSS", "Bootstrap", "React", "Angular", "Vue", "jQuery", "Razor", "Node.js", "Express",
        "Django", "Flask", "FastAPI", "Spring Boot", "Pandas", "NumPy", "Scikit-learn", "TensorFlow", "PyTorch",
        "Machine Learning", "Data Structures", "Algorithms", "OOP", "Design Patterns", "Microservices",
        "Git", "GitHub", "Docker", "Kubernetes", "Azure", "AWS", "CI/CD", "Jenkins", "Linux",
        "Agile", "Scrum", "JIRA", "Unit Testing", "Dependency Injection", "JWT", "OAuth", "Serilog",
        "Power BI", "Excel", "Data Analysis", "Networking", "Cyber Security"
    };
}
