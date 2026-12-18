namespace ResumeJobMatcher.Models.ViewModels;

public class ErrorViewModel
{
    public int Code { get; set; } = 500;
    public string Message { get; set; } = "Something went wrong.";
    public string? RequestId { get; set; }
}

public record UploadOutcome(string FileName, bool Success, string Message);

public class UploadPageViewModel
{
    public List<UploadOutcome> Outcomes { get; set; } = new();
}

public class MatchingIndexViewModel
{
    public List<JobDescription> Jobs { get; set; } = new();
}

public class MatchResultsViewModel
{
    public JobDescription Job { get; set; } = null!;
    public IReadOnlyList<MatchResult> Results { get; set; } = new List<MatchResult>();
    public MatchResult? Best { get; set; }
}

public class ResumeJobSelectionViewModel
{
    public List<Resume> Resumes { get; set; } = new();
    public List<JobDescription> Jobs { get; set; } = new();
}

public class ReportsIndexViewModel
{
    public bool IsAdmin { get; set; }
    public List<JobDescription> Jobs { get; set; } = new();
    public List<MatchResult> MyResults { get; set; } = new();
}
