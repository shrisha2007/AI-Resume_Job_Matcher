using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class ResumesController : BaseController
{
    private readonly IResumeService _resumes;
    public ResumesController(IResumeService resumes) => _resumes = resumes;

    public async Task<IActionResult> Index() =>
        View(IsAdmin ? await _resumes.GetAllAsync() : await _resumes.GetForOwnerAsync(CurrentUserId));

    [HttpGet]
    public IActionResult Upload() => View(new UploadPageViewModel());

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(52428800)]
    public async Task<IActionResult> Upload(List<IFormFile> files)
    {
        var vm = new UploadPageViewModel();
        if (files == null || files.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Please select at least one PDF file.");
            return View(vm);
        }

        foreach (var file in files)
        {
            await using var stream = file.OpenReadStream();
            var r = await _resumes.UploadAsync(file.FileName, file.ContentType, stream, CurrentUserId);
            vm.Outcomes.Add(new UploadOutcome(file.FileName, r.Success,
                r.Success ? $"Uploaded. Candidate detected: {r.Resume!.CandidateName}" : r.Error!));
        }
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var resume = await _resumes.GetByIdAsync(id);
        if (resume is null) return NotFound();
        if (!_resumes.CanAccess(resume, CurrentUserId, IsAdmin)) return Forbid();
        return View(resume);
    }

    // Files live outside wwwroot and are only served through this authorised action.
    public async Task<IActionResult> Download(int id)
    {
        var resume = await _resumes.GetByIdAsync(id);
        if (resume is null) return NotFound();
        if (!_resumes.CanAccess(resume, CurrentUserId, IsAdmin)) return Forbid();
        return File(_resumes.OpenFile(resume), "application/pdf", resume.FileName);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _resumes.DeleteAsync(id, CurrentUserId, IsAdmin)) return NotFound();
        TempData["Success"] = "Resume deleted.";
        return RedirectToAction(nameof(Index));
    }
}
