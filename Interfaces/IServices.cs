using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Interfaces;

public interface IJobService
{
    Task<List<JobDescription>> GetAllAsync(string? search = null);
    Task<JobDescription?> GetByIdAsync(int id);
    Task<JobDescription> CreateAsync(JobDescription job);
    Task<bool> UpdateAsync(JobDescription job);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
}

public record ResumeUploadResult(bool Success, string? Error, Resume? Resume);

public interface IResumeService
{
    Task<ResumeUploadResult> UploadAsync(string fileName, string? contentType, Stream content, string ownerId);
    Task<List<Resume>> GetAllAsync();
    Task<List<Resume>> GetForOwnerAsync(string ownerId);
    Task<Resume?> GetByIdAsync(int id);
    bool CanAccess(Resume resume, string userId, bool isAdmin);
    Task<bool> DeleteAsync(int id, string userId, bool isAdmin);
    Stream OpenFile(Resume resume);
    Task<int> CountAsync();
}

public interface IPdfTextExtractor
{
    /// <summary>Extracts plain text from PDF bytes. Throws if the file is not a readable PDF.</summary>
    string ExtractText(byte[] pdfBytes);
}

public record ParsedResume(string Name, string Skills, string Education, string Experience, string Projects, int ExperienceYears);

public interface IResumeParser
{
    ParsedResume Parse(string text, string fallbackName);
}

public interface IMatchingService
{
    /// <summary>Pure calculation (no database access) - compares one resume with one job.</summary>
    MatchResult CalculateScore(Resume resume, JobDescription job);
    Task<IReadOnlyList<MatchResult>> RunMatchingForJobAsync(int jobId);
    Task<MatchResult> MatchResumeToJobAsync(int resumeId, int jobId);
    Task<IReadOnlyList<MatchResult>> GetRankingAsync(int jobId);
    Task<MatchResult?> GetBestMatchAsync(int jobId);
    Task<MatchResult?> GetResultByIdAsync(int id);
    Task<IReadOnlyList<MatchResult>> GetResultsForOwnerAsync(string ownerId);
    Task<int> CountAsync();
}

public interface IImprovementService
{
    Task<ImprovementReport> GenerateAsync(int resumeId, int jobId, string requesterId, bool isAdmin);
    Task<ImprovementReport?> GetReportAsync(int id);
    /// <summary>Pass null to list every report (admin).</summary>
    Task<List<ImprovementReport>> GetReportsAsync(string? ownerId);
}

public interface IReportService
{
    Task<byte[]> GenerateJobRankingReportAsync(int jobId);
    Task<byte[]> GenerateCandidateReportAsync(string ownerId, string candidateLabel);
}

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetAdminAsync();
    Task<CandidateDashboardViewModel> GetCandidateAsync(string ownerId);
}

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(ApplicationUser user, IList<string> roles);
}

public interface IAppEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody);
}
