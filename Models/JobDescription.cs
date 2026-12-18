using System.ComponentModel.DataAnnotations;

namespace ResumeJobMatcher.Models;

public class JobDescription
{
    public int Id { get; set; }

    [Required, StringLength(150), Display(Name = "Job Title")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(150), Display(Name = "Company Name")]
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>Comma separated, e.g. "C#, SQL, ASP.NET Core".</summary>
    [Required, StringLength(1000), Display(Name = "Required Skills (comma separated)")]
    public string RequiredSkills { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Qualifications { get; set; } = string.Empty;

    [Range(0, 50), Display(Name = "Experience Required (years)")]
    public int ExperienceRequired { get; set; }

    [Required, StringLength(4000), Display(Name = "Job Details")]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();
}
