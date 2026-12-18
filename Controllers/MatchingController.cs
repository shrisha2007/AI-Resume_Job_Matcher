using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class MatchingController : BaseController
{
    private readonly IMatchingService _matching;
    private readonly IJobService _jobs;
    private readonly IResumeService _resumes;

    public MatchingController(IMatchingService matching, IJobService jobs, IResumeService resumes)
    {
        _matching = matching; _jobs = jobs; _resumes = resumes;
    }

    // ----- Admin: rank all resumes for a job -----
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Index() => View(new MatchingIndexViewModel { Jobs = await _jobs.GetAllAsync() });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Run(int jobId)
    {
        await _matching.RunMatchingForJobAsync(jobId);
        return RedirectToAction(nameof(Results), new { jobId });
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Results(int jobId)
    {
        var job = await _jobs.GetByIdAsync(jobId);
        if (job is null) return NotFound();
        var results = await _matching.GetRankingAsync(jobId);
        return View(new MatchResultsViewModel { Job = job, Results = results, Best = results.FirstOrDefault() });
    }

    // ----- Candidate: check own resume against a job -----
    [Authorize(Roles = AppRoles.Candidate)]
    public async Task<IActionResult> Check() => View(new ResumeJobSelectionViewModel
    {
        Resumes = await _resumes.GetForOwnerAsync(CurrentUserId),
        Jobs = await _jobs.GetAllAsync()
    });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Candidate)]
    public async Task<IActionResult> Check(int resumeId, int jobId)
    {
        var resume = await _resumes.GetByIdAsync(resumeId);
        if (resume is null) return NotFound();
        if (!_resumes.CanAccess(resume, CurrentUserId, false)) return Forbid();
        var result = await _matching.MatchResumeToJobAsync(resumeId, jobId);
        return RedirectToAction(nameof(Result), new { id = result.Id });
    }

    public async Task<IActionResult> Result(int id)
    {
        var result = await _matching.GetResultByIdAsync(id);
        if (result is null) return NotFound();
        if (!IsAdmin && result.Resume?.OwnerId != CurrentUserId) return Forbid();
        return View(result);
    }
}
