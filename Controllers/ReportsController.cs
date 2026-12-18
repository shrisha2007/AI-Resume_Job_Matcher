using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class ReportsController : BaseController
{
    private readonly IReportService _reports;
    private readonly IJobService _jobs;
    private readonly IMatchingService _matching;

    public ReportsController(IReportService reports, IJobService jobs, IMatchingService matching)
    {
        _reports = reports; _jobs = jobs; _matching = matching;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new ReportsIndexViewModel { IsAdmin = IsAdmin };
        if (IsAdmin) vm.Jobs = await _jobs.GetAllAsync();
        else vm.MyResults = (await _matching.GetResultsForOwnerAsync(CurrentUserId)).ToList();
        return View(vm);
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> JobRanking(int jobId)
    {
        var bytes = await _reports.GenerateJobRankingReportAsync(jobId);
        return File(bytes, "application/pdf", $"ranking-report-job-{jobId}.pdf");
    }

    [Authorize(Roles = AppRoles.Candidate)]
    public async Task<IActionResult> MyReport()
    {
        var bytes = await _reports.GenerateCandidateReportAsync(CurrentUserId, User.Identity?.Name ?? "Candidate");
        return File(bytes, "application/pdf", "my-resume-analysis.pdf");
    }
}
