using System.ComponentModel.DataAnnotations;

namespace ResumeJobMatcher.Models.Dtos;

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required, StringLength(100)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
}

public class JobRequest
{
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(150)] public string CompanyName { get; set; } = string.Empty;
    [Required, StringLength(1000)] public string RequiredSkills { get; set; } = string.Empty;
    [Required, StringLength(1000)] public string Qualifications { get; set; } = string.Empty;
    [Range(0, 50)] public int ExperienceRequired { get; set; }
    [Required, StringLength(4000)] public string Details { get; set; } = string.Empty;
}

public class JobDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string RequiredSkills { get; set; } = string.Empty;
    public string Qualifications { get; set; } = string.Empty;
    public int ExperienceRequired { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static JobDto From(JobDescription j) => new()
    {
        Id = j.Id, Title = j.Title, CompanyName = j.CompanyName, RequiredSkills = j.RequiredSkills,
        Qualifications = j.Qualifications, ExperienceRequired = j.ExperienceRequired,
        Details = j.Details, CreatedAt = j.CreatedAt
    };
}

public class ResumeDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string CandidateName { get; set; } = string.Empty;
    public List<string> Skills { get; set; } = new();
    public string Education { get; set; } = string.Empty;
    public string Experience { get; set; } = string.Empty;
    public string Projects { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public DateTime UploadedAt { get; set; }

    public static ResumeDto From(Resume r) => new()
    {
        Id = r.Id, FileName = r.FileName, CandidateName = r.CandidateName,
        Skills = Services.TextUtils.SplitList(r.Skills), Education = r.Education,
        Experience = r.Experience, Projects = r.Projects, ExperienceYears = r.ExperienceYears,
        UploadedAt = r.UploadedAt
    };
}

public class MatchResultDto
{
    public int Id { get; set; }
    public int ResumeId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public int JobDescriptionId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public double SkillScore { get; set; }
    public double QualificationScore { get; set; }
    public double ExperienceScore { get; set; }
    public double KeywordScore { get; set; }
    public double OverallScore { get; set; }
    public List<string> MatchedSkills { get; set; } = new();
    public List<string> MissingSkills { get; set; } = new();
    public DateTime CreatedAt { get; set; }

    public static MatchResultDto From(MatchResult m) => new()
    {
        Id = m.Id, ResumeId = m.ResumeId, CandidateName = m.Resume?.CandidateName ?? "",
        JobDescriptionId = m.JobDescriptionId, JobTitle = m.JobDescription?.Title ?? "",
        SkillScore = m.SkillScore, QualificationScore = m.QualificationScore,
        ExperienceScore = m.ExperienceScore, KeywordScore = m.KeywordScore, OverallScore = m.OverallScore,
        MatchedSkills = Services.TextUtils.SplitList(m.MatchedSkills),
        MissingSkills = Services.TextUtils.SplitList(m.MissingSkills), CreatedAt = m.CreatedAt
    };
}
