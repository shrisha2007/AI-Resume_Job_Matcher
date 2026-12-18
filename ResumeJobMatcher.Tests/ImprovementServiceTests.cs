using Microsoft.Extensions.Logging.Abstractions;
using ResumeJobMatcher.Services;

namespace ResumeJobMatcher.Tests;

public class ImprovementServiceTests
{
    private static ImprovementService Svc(ResumeJobMatcher.Data.ApplicationDbContext db) =>
        new(db, new MatchingService(db, NullLogger<MatchingService>.Instance), Factory.EmptyConfig(),
            new FakeHttpClientFactory(), NullLogger<ImprovementService>.Instance);

    [Fact]
    public async Task WithoutApiKey_UsesRuleBasedFallback_AndSavesReport()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(skills: "C#, Docker"); db.JobDescriptions.Add(job);
        var resume = Samples.Resume("C#", 1); db.Resumes.Add(resume);
        await db.SaveChangesAsync();

        var report = await Svc(db).GenerateAsync(resume.Id, job.Id, "user1", false);

        Assert.Equal("Rule-based", report.Source);
        Assert.Contains("Docker", report.MissingSkills);
        Assert.Contains("Docker", report.Suggestions);
        Assert.Contains("C#", report.MatchedSkills);
        Assert.NotEmpty(report.WeakSections);
        Assert.Single(db.ImprovementReports);
    }

    [Fact]
    public async Task CandidateCannotGenerateReportForSomeoneElsesResume()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); db.JobDescriptions.Add(job);
        var resume = Samples.Resume("C#", 1, owner: "owner"); db.Resumes.Add(resume);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Svc(db).GenerateAsync(resume.Id, job.Id, "other", false));
        Assert.NotNull(await Svc(db).GenerateAsync(resume.Id, job.Id, "admin", true));   // admins may
    }

    [Fact]
    public async Task ReportsList_IsFilteredByOwner()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); db.JobDescriptions.Add(job);
        var r1 = Samples.Resume("C#", 1, owner: "a"); var r2 = Samples.Resume("C#", 1, owner: "b");
        db.Resumes.AddRange(r1, r2); await db.SaveChangesAsync();
        var svc = Svc(db);
        await svc.GenerateAsync(r1.Id, job.Id, "a", false);
        await svc.GenerateAsync(r2.Id, job.Id, "b", false);

        Assert.Single(await svc.GetReportsAsync("a"));
        Assert.Equal(2, (await svc.GetReportsAsync(null)).Count);
    }
}
