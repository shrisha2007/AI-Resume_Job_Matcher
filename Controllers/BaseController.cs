using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Controllers;

public abstract class BaseController : Controller
{
    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    protected bool IsAdmin => User.IsInRole(AppRoles.Admin);
}
