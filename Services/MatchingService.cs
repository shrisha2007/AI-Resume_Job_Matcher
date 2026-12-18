using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Services;

/// <summary>
/// Scoring model (weights): skills 50%, qualifications 20%, experience 15%, job keywords 15%.
/// </summary>
public class MatchingService : IMatchingService
{
    public const double SkillWeight = 0.50, QualificationWeight = 0.20, ExperienceWeight = 0.15, KeywordWeight = 0.15;

    private readonly ApplicationDbContext _db;
    private readonly ILogger<MatchingService> _logger;

    public MatchingService(ApplicationDbContext db, ILogger<MatchingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public MatchResult CalculateScore(Resume resume, JobDescription job)
    {
        var resumeText = string.Join("\n", resume.ExtractedText, resume.Skills, resume.Education, resume.Experience, resume.Projects);

        // Skills
        var required = TextUtils.SplitList(job.RequiredSkills);
        var matched = required.Where(s => TextUtils.ContainsTerm(resumeText, s)).ToList();
        var missing = required.Except(matched, StringComparer.OrdinalIgnoreCase).ToList();
        var skillScore = required.Count == 0 ? 100 : matched.Count * 100.0 / required.Count;

        // Qualifications (keyword overlap with the education section + full text)
        var qualKeywords = TextUtils.Keywords(job.Qualifications);
        var eduText = resume.Education + "\n" + resume.ExtractedText;
        var qualScore = qualKeywords.Count == 0
            ? 100
            : qualKeywords.Count(k => TextUtils.ContainsTerm(eduText, k)) * 100.0 / qualKeywords.Count;

        // Experience (capped at 100%)
        var expScore = job.ExperienceRequired <= 0
            ? 100
            : Math.Min(1.0, resume.ExperienceYears / (double)job.ExperienceRequired) * 100;

        // Relevant keywords from the job title + details
        var keywords = TextUtils.Keywords(job.Title + " " + job.Details).Take(40).ToList();
        var keywordScore = keywords.Count == 0
            ? 100
            : keywords.Count(k => TextUtils.ContainsTerm(resumeText, k)) * 100.0 / keywords.Count;

        var overall = skillScore * SkillWeight + qualScore * QualificationWeight +
                      expScore * ExperienceWeight + keywordScore * KeywordWeight;

        return new MatchResult
        {
            ResumeId = resume.Id,
            JobDescriptionId = job.Id,
            SkillScore = Math.Round(skillScore, 1),
            QualificationScore = Math.Round(qualScore, 1),
            ExperienceScore = Math.Round(expScore, 1),
            KeywordScore = Math.Round(keywordScore, 1),
            OverallScore = Math.Round(overall, 1),
            MatchedSkills = string.Join(", ", matched),
            MissingSkills = string.Join(", ", missing),
            CreatedAt = DateTime.UtcNow
        };
    }

    public async Task<IReadOnlyList<MatchResult>> RunMatchingForJobAsync(int jobId)
    {
        var job = await _db.JobDescriptions.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId)
                  ?? throw new KeyNotFoundException($"Job {jobId} was not found.");
        var resumes = await _db.Resumes.AsNoTracking().ToListAsync();

        foreach (var resume in resumes)
            await UpsertAsync(resume, job, save: false);

        await _db.SaveChangesAsync();
        _logger.LogInformation("Matching completed for job {JobId}: {Count} resumes scored", jobId, resumes.Count);
        return await GetRankingAsync(jobId);
    }

    public async Task<MatchResult> MatchResumeToJobAsync(int resumeId, int jobId)
    {
        var resume = await _db.Resumes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == resumeId)
                     ?? throw new KeyNotFoundException($"Resume {resumeId} was not found.");
        var job = await _db.JobDescriptions.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId)
                  ?? throw new KeyNotFoundException($"Job {jobId} was not found.");
        var result = await UpsertAsync(resume, job, save: true);
        _logger.LogInformation("Resume {ResumeId} matched to job {JobId}: {Score}%", resumeId, jobId, result.OverallScore);
        return result;
    }

    // Insert or update the single row for this resume/job pair.
    private async Task<MatchResult> UpsertAsync(Resume resume, JobDescription job, bool save)
    {
        var calc = CalculateScore(resume, job);
        var existing = await _db.MatchResults.FirstOrDefaultAsync(m => m.ResumeId == resume.Id && m.JobDescriptionId == job.Id);
        if (existing is null)
        {
            _db.MatchResults.Add(calc);
            existing = calc;
        }
        else
        {
            existing.SkillScore = calc.SkillScore;
            existing.QualificationScore = calc.QualificationScore;
            existing.ExperienceScore = calc.ExperienceScore;
            existing.KeywordScore = calc.KeywordScore;
            existing.OverallScore = calc.OverallScore;
            existing.MatchedSkills = calc.MatchedSkills;
            existing.MissingSkills = calc.MissingSkills;
            existing.CreatedAt = calc.CreatedAt;
        }
        if (save) await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<IReadOnlyList<MatchResult>> GetRankingAsync(int jobId) =>
        await _db.MatchResults.AsNoTracking()
            .Include(m => m.Resume).Include(m => m.JobDescription)
            .Where(m => m.JobDescriptionId == jobId)
            .OrderByDescending(m => m.OverallScore).ThenBy(m => m.ResumeId)
            .ToListAsync();

    public async Task<MatchResult?> GetBestMatchAsync(int jobId) => (await GetRankingAsync(jobId)).FirstOrDefault();

    public Task<MatchResult?> GetResultByIdAsync(int id) =>
        _db.MatchResults.AsNoTracking().Include(m => m.Resume).Include(m => m.JobDescription)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task<IReadOnlyList<MatchResult>> GetResultsForOwnerAsync(string ownerId) =>
        await _db.MatchResults.AsNoTracking()
            .Include(m => m.Resume).Include(m => m.JobDescription)
            .Where(m => m.Resume!.OwnerId == ownerId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

    public Task<int> CountAsync() => _db.MatchResults.CountAsync();
}
