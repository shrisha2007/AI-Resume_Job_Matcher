using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Models.Dtos;

namespace ResumeJobMatcher.Controllers.Api;

/// <summary>Issues JWT tokens so the API can be tested from Swagger and Postman.</summary>
[ApiController, AllowAnonymous, Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IJwtTokenService _jwt;

    public AuthApiController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IJwtTokenService jwt)
    {
        _users = users; _signIn = signIn; _jwt = jwt;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email);
        if (user is null) return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid email or password." });

        var check = await _signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!check.Succeeded) return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid email or password." });

        var roles = await _users.GetRolesAsync(user);
        var (token, expires) = _jwt.CreateToken(user, roles);
        return new LoginResponse { Token = token, ExpiresAtUtc = expires, Email = user.Email!, Roles = roles };
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email, FullName = request.FullName };
        var result = await _users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["errors"] = result.Errors.Select(e => e.Description).ToArray() }));

        await _users.AddToRoleAsync(user, AppRoles.Candidate);
        return StatusCode(StatusCodes.Status201Created, new { user.Id, user.Email });
    }
}
