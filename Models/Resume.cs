using System.ComponentModel.DataAnnotations;

namespace ResumeJobMatcher.Models;

public class Resume
{
    public int Id { get; set; }

    [Required] public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required, StringLength(260)] public string FileName { get; set; } = string.Empty;
    [Required, StringLength(100)] public string StoredFileName { get; set; } = string.Empty;

    [StringLength(150)] public string CandidateName { get; set; } = string.Empty;
    public string Skills { get; set; } = string.Empty;       // comma separated
    public string Education { get; set; } = string.Empty;
    public string Experience { get; set; } = string.Empty;
    public string Projects { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public string ExtractedText { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MatchResult> MatchResults { get; set; } = new List<MatchResult>();
}
