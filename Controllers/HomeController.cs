using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Models.ViewModels;

namespace ResumeJobMatcher.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Dashboard") : View();

    [ResponseCache(Duration = 0, NoStore = true)]
    public IActionResult Error(int? code, string? id)
    {
        var status = code ?? 500;
        var message = status switch
        {
            400 => "The request was not valid.",
            401 => "Please log in to continue.",
            403 => "You do not have permission to access this resource.",
            404 => "The page or record you requested was not found.",
            _ => "An unexpected error occurred. Please try again."
        };
        Response.StatusCode = status;
        return View(new ErrorViewModel { Code = status, Message = message, RequestId = id ?? HttpContext.TraceIdentifier });
    }
}
