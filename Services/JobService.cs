using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Services;

public class JobService : IJobService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<JobService> _logger;

    public JobService(ApplicationDbContext db, ILogger<JobService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<JobDescription>> GetAllAsync(string? search = null)
    {
        var query = _db.JobDescriptions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(j => j.Title.Contains(s) || j.CompanyName.Contains(s) || j.RequiredSkills.Contains(s));
        }
        return await query.OrderByDescending(j => j.CreatedAt).ThenByDescending(j => j.Id).ToListAsync();
    }

    public Task<JobDescription?> GetByIdAsync(int id) =>
        _db.JobDescriptions.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id);

    public async Task<JobDescription> CreateAsync(JobDescription job)
    {
        job.Id = 0;
        job.CreatedAt = DateTime.UtcNow;
        _db.JobDescriptions.Add(job);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Job {JobId} created: {Title} at {Company}", job.Id, job.Title, job.CompanyName);
        return job;
    }

    public async Task<bool> UpdateAsync(JobDescription job)
    {
        var existing = await _db.JobDescriptions.FirstOrDefaultAsync(j => j.Id == job.Id);
        if (existing is null) return false;

        existing.Title = job.Title;
        existing.CompanyName = job.CompanyName;
        existing.RequiredSkills = job.RequiredSkills;
        existing.Qualifications = job.Qualifications;
        existing.ExperienceRequired = job.ExperienceRequired;
        existing.Details = job.Details;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Job {JobId} updated", job.Id);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.JobDescriptions.FirstOrDefaultAsync(j => j.Id == id);
        if (existing is null) return false;

        // Improvement reports use Restrict (SQL Server cascade-path limit), so remove them explicitly.
        var reports = await _db.ImprovementReports.Where(r => r.JobDescriptionId == id).ToListAsync();
        _db.ImprovementReports.RemoveRange(reports);
        _db.JobDescriptions.Remove(existing);   // match results are removed by cascade
        await _db.SaveChangesAsync();
        _logger.LogInformation("Job {JobId} deleted", id);
        return true;
    }

    public Task<int> CountAsync() => _db.JobDescriptions.CountAsync();
}
