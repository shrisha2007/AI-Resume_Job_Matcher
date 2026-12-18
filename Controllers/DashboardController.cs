using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Controllers;

[Authorize]
public class DashboardController : BaseController
{
    private readonly IDashboardService _dashboard;
    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    public IActionResult Index() =>
        IsAdmin ? RedirectToAction(nameof(Admin))
        : User.IsInRole(AppRoles.Candidate) ? RedirectToAction(nameof(Candidate))
        : Forbid();

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Admin() => View(await _dashboard.GetAdminAsync());

    [Authorize(Roles = AppRoles.Candidate)]
    public async Task<IActionResult> Candidate() => View(await _dashboard.GetCandidateAsync(CurrentUserId));
}
