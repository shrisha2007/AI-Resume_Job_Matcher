namespace ResumeJobMatcher.Models.ViewModels;

public record BestPerJobItem(string JobTitle, string CompanyName, string CandidateName, double Score, int JobId);

public class AdminDashboardViewModel
{
    public int TotalResumes { get; set; }
    public int TotalJobs { get; set; }
    public int TotalCandidates { get; set; }
    public int TotalMatches { get; set; }
    public List<MatchResult> TopRankings { get; set; } = new();
    public List<BestPerJobItem> BestPerJob { get; set; } = new();
}

public class CandidateDashboardViewModel
{
    public List<Resume> Resumes { get; set; } = new();
    public List<MatchResult> Results { get; set; } = new();
    public List<KeyValuePair<string, int>> TopMissingSkills { get; set; } = new();
    public List<ImprovementReport> Reports { get; set; } = new();
}
