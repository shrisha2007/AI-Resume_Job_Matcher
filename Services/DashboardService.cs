using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    public DashboardService(ApplicationDbContext db) => _db = db;

    public async Task<AdminDashboardViewModel> GetAdminAsync()
    {
        var candidates = await (from ur in _db.UserRoles
                                join r in _db.Roles on ur.RoleId equals r.Id
                                where r.Name == AppRoles.Candidate
                                select ur.UserId).CountAsync();

        var all = await _db.MatchResults.AsNoTracking()
            .Include(m => m.Resume).Include(m => m.JobDescription).ToListAsync();

        return new AdminDashboardViewModel
        {
            TotalResumes = await _db.Resumes.CountAsync(),
            TotalJobs = await _db.JobDescriptions.CountAsync(),
            TotalCandidates = candidates,
            TotalMatches = all.Count,
            TopRankings = all.OrderByDescending(m => m.OverallScore).Take(10).ToList(),
            BestPerJob = all.GroupBy(m => m.JobDescriptionId)
                .Select(g => g.OrderByDescending(m => m.OverallScore).First())
                .Select(m => new BestPerJobItem(m.JobDescription?.Title ?? "", m.JobDescription?.CompanyName ?? "",
                    m.Resume?.CandidateName ?? "", m.OverallScore, m.JobDescriptionId))
                .OrderByDescending(x => x.Score).ToList()
        };
    }

    public async Task<CandidateDashboardViewModel> GetCandidateAsync(string ownerId)
    {
        var results = await _db.MatchResults.AsNoTracking()
            .Include(m => m.Resume).Include(m => m.JobDescription)
            .Where(m => m.Resume!.OwnerId == ownerId)
            .OrderByDescending(m => m.CreatedAt).ToListAsync();

        var missing = results.SelectMany(m => TextUtils.SplitList(m.MissingSkills))
            .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
            .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
            .OrderByDescending(kv => kv.Value).Take(10).ToList();

        return new CandidateDashboardViewModel
        {
            Resumes = await _db.Resumes.AsNoTracking().Where(r => r.OwnerId == ownerId)
                .OrderByDescending(r => r.UploadedAt).ToListAsync(),
            Results = results,
            TopMissingSkills = missing,
            Reports = await _db.ImprovementReports.AsNoTracking().Include(r => r.JobDescription)
                .Where(r => r.OwnerId == ownerId).OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync()
        };
    }
}
