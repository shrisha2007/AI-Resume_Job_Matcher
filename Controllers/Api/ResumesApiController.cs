using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.Dtos;

namespace ResumeJobMatcher.Controllers.Api;

[ApiController, Route("api/resumes"), Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class ResumesApiController : ControllerBase
{
    private readonly IResumeService _resumes;
    public ResumesApiController(IResumeService resumes) => _resumes = resumes;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    /// <summary>Admins see all resumes, candidates only their own.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ResumeDto>>> GetAll() =>
        Ok((IsAdmin ? await _resumes.GetAllAsync() : await _resumes.GetForOwnerAsync(UserId)).Select(ResumeDto.From));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ResumeDto>> Get(int id)
    {
        var resume = await _resumes.GetByIdAsync(id);
        if (resume is null) return NotFound();
        if (!_resumes.CanAccess(resume, UserId, IsAdmin)) return StatusCode(StatusCodes.Status403Forbidden);
        return ResumeDto.From(resume);
    }

    /// <summary>Upload one PDF (multipart/form-data, field name "file").</summary>
    [HttpPost, Consumes("multipart/form-data"), RequestSizeLimit(52428800)]
    public async Task<ActionResult<ResumeDto>> Upload(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        var result = await _resumes.UploadAsync(file.FileName, file.ContentType, stream, UserId);
        if (!result.Success) return BadRequest(new ProblemDetails { Status = 400, Title = result.Error });
        return CreatedAtAction(nameof(Get), new { id = result.Resume!.Id }, ResumeDto.From(result.Resume));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) =>
        await _resumes.DeleteAsync(id, UserId, IsAdmin) ? NoContent() : NotFound();
}
