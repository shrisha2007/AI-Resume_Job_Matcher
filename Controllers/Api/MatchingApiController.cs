using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.Dtos;

namespace ResumeJobMatcher.Controllers.Api;

[ApiController, Route("api/matching"), Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class MatchingApiController : ControllerBase
{
    private readonly IMatchingService _matching;
    private readonly IResumeService _resumes;

    public MatchingApiController(IMatchingService matching, IResumeService resumes)
    {
        _matching = matching; _resumes = resumes;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    /// <summary>Admin: score every resume against a job and return the ranking.</summary>
    [HttpPost("jobs/{jobId:int}/run"), Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<ActionResult<IEnumerable<MatchResultDto>>> Run(int jobId) =>
        Ok((await _matching.RunMatchingForJobAsync(jobId)).Select(MatchResultDto.From));

    [HttpGet("jobs/{jobId:int}/ranking"), Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<ActionResult<IEnumerable<MatchResultDto>>> Ranking(int jobId) =>
        Ok((await _matching.GetRankingAsync(jobId)).Select(MatchResultDto.From));

    [HttpGet("jobs/{jobId:int}/best"), Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<ActionResult<MatchResultDto>> Best(int jobId)
    {
        var best = await _matching.GetBestMatchAsync(jobId);
        return best is null ? NotFound() : MatchResultDto.From(best);
    }

    /// <summary>Results for the signed-in user's own resumes.</summary>
    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<MatchResultDto>>> My() =>
        Ok((await _matching.GetResultsForOwnerAsync(UserId)).Select(MatchResultDto.From));

    /// <summary>Match one resume to one job (owner or admin).</summary>
    [HttpPost("resumes/{resumeId:int}/jobs/{jobId:int}")]
    public async Task<ActionResult<MatchResultDto>> Match(int resumeId, int jobId)
    {
        var resume = await _resumes.GetByIdAsync(resumeId);
        if (resume is null) return NotFound();
        if (!_resumes.CanAccess(resume, UserId, IsAdmin)) return StatusCode(StatusCodes.Status403Forbidden);
        var result = await _matching.MatchResumeToJobAsync(resumeId, jobId);
        return MatchResultDto.From(result);
    }
}
