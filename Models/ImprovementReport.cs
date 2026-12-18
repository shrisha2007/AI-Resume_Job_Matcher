namespace ResumeJobMatcher.Models;

public class ImprovementReport
{
    public int Id { get; set; }
    public int ResumeId { get; set; }
    public Resume? Resume { get; set; }
    public int JobDescriptionId { get; set; }
    public JobDescription? JobDescription { get; set; }
    public string OwnerId { get; set; } = string.Empty;

    public double OverallScore { get; set; }
    public string MatchedSkills { get; set; } = string.Empty;
    public string MissingSkills { get; set; } = string.Empty;
    public string WeakSections { get; set; } = string.Empty;   // newline separated
    public string Suggestions { get; set; } = string.Empty;    // newline separated
    public string Source { get; set; } = "Rule-based";         // "AI" or "Rule-based"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
