using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Controllers;
using ResumeJobMatcher.Controllers.Api;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Tests;

/// <summary>Verifies Identity persistence (hashing, roles) and that role-based authorization is declared on controllers.</summary>
public class SecurityTests
{
    private static ServiceProvider BuildIdentity()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>(o => { o.User.RequireUniqueEmail = true; o.Password.RequiredLength = 8; })
            .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Password_IsHashed_AndVerifiable()
    {
        using var sp = BuildIdentity();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = "a@b.com", Email = "a@b.com", FullName = "A" };

        Assert.True((await users.CreateAsync(user, "Str0ng@Pass")).Succeeded);

        var stored = (await users.FindByEmailAsync("a@b.com"))!;
        Assert.NotEqual("Str0ng@Pass", stored.PasswordHash);
        Assert.True(await users.CheckPasswordAsync(stored, "Str0ng@Pass"));
        Assert.False(await users.CheckPasswordAsync(stored, "wrong"));
    }

    [Fact]
    public async Task WeakPasswords_AndDuplicateEmails_AreRejected()
    {
        using var sp = BuildIdentity();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.False((await users.CreateAsync(new ApplicationUser { UserName = "x@y.com", Email = "x@y.com" }, "123")).Succeeded);
        Assert.True((await users.CreateAsync(new ApplicationUser { UserName = "x@y.com", Email = "x@y.com" }, "Str0ng@Pass")).Succeeded);
        Assert.False((await users.CreateAsync(new ApplicationUser { UserName = "x2@y.com", Email = "x@y.com" }, "Str0ng@Pass")).Succeeded);
    }

    [Fact]
    public async Task Roles_AreStoredAndAssignedToUsers()
    {
        using var sp = BuildIdentity();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await roles.CreateAsync(new IdentityRole(AppRoles.Admin));
        await roles.CreateAsync(new IdentityRole(AppRoles.Candidate));

        var admin = new ApplicationUser { UserName = "admin@x.com", Email = "admin@x.com" };
        var cand = new ApplicationUser { UserName = "cand@x.com", Email = "cand@x.com" };
        await users.CreateAsync(admin, "Str0ng@Pass"); await users.CreateAsync(cand, "Str0ng@Pass");
        await users.AddToRoleAsync(admin, AppRoles.Admin); await users.AddToRoleAsync(cand, AppRoles.Candidate);

        Assert.True(await users.IsInRoleAsync(admin, AppRoles.Admin));
        Assert.False(await users.IsInRoleAsync(cand, AppRoles.Admin));
        Assert.True(await users.IsInRoleAsync(cand, AppRoles.Candidate));
    }

    // ---------- authorization attributes ----------
    private static bool RequiresRole(MemberInfo m, string role) =>
        m.GetCustomAttributes<AuthorizeAttribute>(true)
            .Any(a => a.Roles?.Split(',').Contains(role) == true);

    private static bool IsProtected(Type t) =>
        t.GetCustomAttributes<AuthorizeAttribute>(true).Any();

    [Theory]
    [InlineData("Create")]
    [InlineData("Edit")]
    [InlineData("Delete")]
    [InlineData("DeleteConfirmed")]
    public void JobsController_WriteActions_RequireAdmin(string action)
    {
        var methods = typeof(JobsController).GetMethods().Where(m => m.Name == action).ToList();
        Assert.NotEmpty(methods);
        Assert.All(methods, m => Assert.True(RequiresRole(m, AppRoles.Admin), $"{action} must require Admin"));
    }

    [Fact]
    public void Dashboards_AreRoleSpecific()
    {
        Assert.True(RequiresRole(typeof(DashboardController).GetMethod("Admin")!, AppRoles.Admin));
        Assert.True(RequiresRole(typeof(DashboardController).GetMethod("Candidate")!, AppRoles.Candidate));
        Assert.True(IsProtected(typeof(DashboardController)));
    }

    [Theory]
    [InlineData("Index")]
    [InlineData("Run")]
    [InlineData("Results")]
    public void Matching_AdminActions_RequireAdmin(string action) =>
        Assert.All(typeof(MatchingController).GetMethods().Where(m => m.Name == action && m.DeclaringType == typeof(MatchingController)),
            m => Assert.True(RequiresRole(m, AppRoles.Admin)));

    [Fact]
    public void ProtectedControllers_AllRequireAuthentication()
    {
        foreach (var t in new[] { typeof(JobsController), typeof(ResumesController), typeof(MatchingController),
                     typeof(ImprovementController), typeof(ReportsController), typeof(JobsApiController),
                     typeof(ResumesApiController), typeof(MatchingApiController) })
            Assert.True(IsProtected(t), $"{t.Name} must be [Authorize]");
    }

    [Fact]
    public void ApiWriteActions_RequireAdmin()
    {
        foreach (var name in new[] { "Create", "Update", "Delete" })
            Assert.True(RequiresRole(typeof(JobsApiController).GetMethod(name)!, AppRoles.Admin), name);
        Assert.True(RequiresRole(typeof(MatchingApiController).GetMethod("Run")!, AppRoles.Admin));
    }

    [Fact]
    public void AccountActions_ForLoggedOutUsers_AreAnonymous()
    {
        foreach (var name in new[] { "Login", "Register", "ForgotPassword", "ResetPassword" })
            Assert.All(typeof(AccountController).GetMethods().Where(m => m.Name == name),
                m => Assert.NotEmpty(m.GetCustomAttributes<AllowAnonymousAttribute>()));
    }

    [Fact]
    public void PostActions_ValidateAntiForgeryTokens()
    {
        var posts = new[] { typeof(AccountController), typeof(JobsController), typeof(ResumesController), typeof(MatchingController) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes<HttpPostAttribute>().Any());
        Assert.All(posts, m => Assert.NotEmpty(m.GetCustomAttributes<ValidateAntiForgeryTokenAttribute>()));
    }
}

public class DatabaseOperationTests
{
    [Fact]
    public async Task Cascade_DeletingResume_RemovesItsMatchResults()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); var resume = Samples.Resume("C#", 1);
        db.JobDescriptions.Add(job); db.Resumes.Add(resume); await db.SaveChangesAsync();
        db.MatchResults.Add(new MatchResult { ResumeId = resume.Id, JobDescriptionId = job.Id, OverallScore = 50 });
        await db.SaveChangesAsync();

        // load the dependent so the in-memory provider can apply the cascade (SQL Server does it itself)
        var loaded = await db.Resumes.Include(r => r.MatchResults).FirstAsync();
        db.Resumes.Remove(loaded); await db.SaveChangesAsync();

        Assert.Empty(db.MatchResults);
    }

    [Fact]
    public async Task Crud_PersistsAllJobFields()
    {
        using var db = TestDb.Create();
        db.JobDescriptions.Add(new JobDescription { Title = "T", CompanyName = "C", RequiredSkills = "S", Qualifications = "Q", ExperienceRequired = 3, Details = "D" });
        await db.SaveChangesAsync();

        var j = await db.JobDescriptions.SingleAsync();
        Assert.Equal((3, "T", "C", "S", "Q", "D"), (j.ExperienceRequired, j.Title, j.CompanyName, j.RequiredSkills, j.Qualifications, j.Details));
    }
}
