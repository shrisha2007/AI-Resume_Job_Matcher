using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.Dtos;

namespace ResumeJobMatcher.Controllers.Api;

[ApiController, Route("api/jobs"), Authorize(AuthenticationSchemes = AuthSchemes.Api)]
public class JobsApiController : ControllerBase
{
    private readonly IJobService _jobs;
    public JobsApiController(IJobService jobs) => _jobs = jobs;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<JobDto>>> GetAll([FromQuery] string? search) =>
        Ok((await _jobs.GetAllAsync(search)).Select(JobDto.From));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<JobDto>> Get(int id)
    {
        var job = await _jobs.GetByIdAsync(id);
        return job is null ? NotFound() : JobDto.From(job);
    }

    [HttpPost, Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<ActionResult<JobDto>> Create(JobRequest request)
    {
        var created = await _jobs.CreateAsync(Map(request, new JobDescription()));
        return CreatedAtAction(nameof(Get), new { id = created.Id }, JobDto.From(created));
    }

    [HttpPut("{id:int}"), Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<IActionResult> Update(int id, JobRequest request)
    {
        var job = Map(request, new JobDescription { Id = id });
        return await _jobs.UpdateAsync(job) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = AppRoles.Admin, AuthenticationSchemes = AuthSchemes.Api)]
    public async Task<IActionResult> Delete(int id) => await _jobs.DeleteAsync(id) ? NoContent() : NotFound();

    private static JobDescription Map(JobRequest r, JobDescription j)
    {
        j.Title = r.Title; j.CompanyName = r.CompanyName; j.RequiredSkills = r.RequiredSkills;
        j.Qualifications = r.Qualifications; j.ExperienceRequired = r.ExperienceRequired; j.Details = r.Details;
        return j;
    }
}
