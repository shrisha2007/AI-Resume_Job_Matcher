using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class ImprovementController : BaseController
{
    private readonly IImprovementService _improvement;
    private readonly IJobService _jobs;
    private readonly IResumeService _resumes;

    public ImprovementController(IImprovementService improvement, IJobService jobs, IResumeService resumes)
    {
        _improvement = improvement; _jobs = jobs; _resumes = resumes;
    }

    public async Task<IActionResult> Index() => View(new ResumeJobSelectionViewModel
    {
        Resumes = IsAdmin ? await _resumes.GetAllAsync() : await _resumes.GetForOwnerAsync(CurrentUserId),
        Jobs = await _jobs.GetAllAsync()
    });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int resumeId, int jobId)
    {
        var report = await _improvement.GenerateAsync(resumeId, jobId, CurrentUserId, IsAdmin);
        return RedirectToAction(nameof(Details), new { id = report.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var report = await _improvement.GetReportAsync(id);
        if (report is null) return NotFound();
        if (!IsAdmin && report.OwnerId != CurrentUserId) return Forbid();   // candidates see only their own
        return View(report);
    }

    public async Task<IActionResult> MyReports() =>
        View(await _improvement.GetReportsAsync(IsAdmin ? null : CurrentUserId));
}
