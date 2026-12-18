using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class JobsController : BaseController
{
    private const string Fields = "Title,CompanyName,RequiredSkills,Qualifications,ExperienceRequired,Details";
    private readonly IJobService _jobs;
    public JobsController(IJobService jobs) => _jobs = jobs;

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _jobs.GetAllAsync(search));
    }

    public async Task<IActionResult> Details(int id)
    {
        var job = await _jobs.GetByIdAsync(id);
        return job is null ? NotFound() : View(job);
    }

    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult Create() => View(new JobDescription());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([Bind(Fields)] JobDescription job)
    {
        if (!ModelState.IsValid) return View(job);
        await _jobs.CreateAsync(job);
        TempData["Success"] = "Job description created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var job = await _jobs.GetByIdAsync(id);
        return job is null ? NotFound() : View(job);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind("Id," + Fields)] JobDescription job)
    {
        if (id != job.Id) return BadRequest();
        if (!ModelState.IsValid) return View(job);
        if (!await _jobs.UpdateAsync(job)) return NotFound();
        TempData["Success"] = "Job description updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var job = await _jobs.GetByIdAsync(id);
        return job is null ? NotFound() : View(job);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await _jobs.DeleteAsync(id)) return NotFound();
        TempData["Success"] = "Job description deleted.";
        return RedirectToAction(nameof(Index));
    }
}
