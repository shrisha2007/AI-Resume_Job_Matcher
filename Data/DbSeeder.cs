using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        var config = sp.GetRequiredService<IConfiguration>();

        // Use migrations when they exist, otherwise create the schema directly.
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AppRoles.Admin, AppRoles.Candidate })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var email = config["Seed:AdminEmail"] ?? "admin@resumematcher.local";
        var password = config["Seed:AdminPassword"] ?? "Admin@12345";
        if (await users.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true,
                FullName = config["Seed:AdminFullName"] ?? "System Admin"
            };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) await users.AddToRoleAsync(admin, AppRoles.Admin);
            else logger.LogError("Admin seed failed: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        if (!await db.JobDescriptions.AnyAsync())
        {
            db.JobDescriptions.AddRange(
                new JobDescription
                {
                    Title = ".NET Backend Developer", CompanyName = "Contoso Tech",
                    RequiredSkills = "C#, ASP.NET Core, Entity Framework Core, SQL Server, REST API, Git",
                    Qualifications = "Bachelor degree in Computer Science or Computer Applications",
                    ExperienceRequired = 2,
                    Details = "Build and maintain backend web services and APIs using ASP.NET Core and SQL Server."
                },
                new JobDescription
                {
                    Title = "Python Developer", CompanyName = "Fabrikam Labs",
                    RequiredSkills = "Python, Django, SQL, Git, Docker",
                    Qualifications = "Bachelor degree in Computer Science",
                    ExperienceRequired = 1,
                    Details = "Develop Python services, automation scripts and data pipelines."
                });
            await db.SaveChangesAsync();
        }
    }
}
