namespace ResumeJobMatcher.Models;

public class MatchResult
{
    public int Id { get; set; }
    public int ResumeId { get; set; }
    public Resume? Resume { get; set; }
    public int JobDescriptionId { get; set; }
    public JobDescription? JobDescription { get; set; }

    public double SkillScore { get; set; }
    public double QualificationScore { get; set; }
    public double ExperienceScore { get; set; }
    public double KeywordScore { get; set; }
    public double OverallScore { get; set; }

    public string MatchedSkills { get; set; } = string.Empty;   // comma separated
    public string MissingSkills { get; set; } = string.Empty;   // comma separated

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
