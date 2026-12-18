using Microsoft.Extensions.Logging.Abstractions;
using ResumeJobMatcher.Services;

namespace ResumeJobMatcher.Tests;

public class MatchingServiceTests
{
    private static MatchingService Svc(ResumeJobMatcher.Data.ApplicationDbContext db) =>
        new(db, NullLogger<MatchingService>.Instance);

    [Fact]
    public void FullSkillMatch_GivesHundredSkillScore_AndNoMissingSkills()
    {
        using var db = TestDb.Create();
        var r = Svc(db).CalculateScore(Samples.Resume("C#, SQL, ASP.NET Core", 3), Samples.Job());
        Assert.Equal(100, r.SkillScore);
        Assert.Equal(string.Empty, r.MissingSkills);
        Assert.Equal(3, TextUtils.SplitList(r.MatchedSkills).Count);
    }

    [Fact]
    public void MissingSkills_AreListed_AndLowerTheScore()
    {
        using var db = TestDb.Create();
        var r = Svc(db).CalculateScore(Samples.Resume("C#", 3), Samples.Job());
        Assert.Contains("SQL", r.MissingSkills);
        Assert.Contains("ASP.NET Core", r.MissingSkills);
        Assert.Equal(33.3, r.SkillScore, 1);
    }

    [Fact]
    public void ExperienceScore_IsProportionalAndCappedAtHundred()
    {
        using var db = TestDb.Create();
        var svc = Svc(db);
        Assert.Equal(50, svc.CalculateScore(Samples.Resume("C#", 2), Samples.Job(years: 4)).ExperienceScore);
        Assert.Equal(100, svc.CalculateScore(Samples.Resume("C#", 10), Samples.Job(years: 4)).ExperienceScore);
        Assert.Equal(100, svc.CalculateScore(Samples.Resume("C#", 0), Samples.Job(years: 0)).ExperienceScore);
    }

    [Fact]
    public void OverallScore_UsesDocumentedWeights()
    {
        using var db = TestDb.Create();
        // skills 50%, everything else 100% => 50*.5 + 100*(.2+.15+.15) = 75
        var job = Samples.Job(skills: "C#, SQL", years: 0, qualifications: "", title: "", details: "");
        var r = Svc(db).CalculateScore(Samples.Resume("C#", 0), job);
        Assert.Equal(75.0, r.OverallScore, 1);
    }

    [Fact]
    public void Score_IsAlwaysBetweenZeroAndHundred()
    {
        using var db = TestDb.Create();
        var r = Svc(db).CalculateScore(Samples.Resume("Painting", 0, education: "None"), Samples.Job(years: 5));
        Assert.InRange(r.OverallScore, 0, 100);
    }

    [Fact]
    public void SkillMatching_UsesWholeTerms_SoCDoesNotMatchCSharp()
    {
        Assert.False(TextUtils.ContainsTerm("I know C# and Java", "C"));
        Assert.True(TextUtils.ContainsTerm("I know C, C# and Java", "C"));
        Assert.False(TextUtils.ContainsTerm("JavaScript only", "Java"));
        Assert.False(TextUtils.ContainsTerm("Built with ASP.NET Core", ".NET")); // must not match inside "ASP.NET"
    }

    [Fact]
    public async Task RunMatching_RanksHighestFirst_AndIdentifiesBest()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); db.JobDescriptions.Add(job);
        db.Resumes.AddRange(Samples.Resume("C#", 1, name: "Low"), Samples.Resume("C#, SQL, ASP.NET Core", 5, name: "High"), Samples.Resume("C#, SQL", 2, name: "Mid"));
        await db.SaveChangesAsync();

        var svc = Svc(db);
        var ranking = await svc.RunMatchingForJobAsync(job.Id);

        Assert.Equal(new[] { "High", "Mid", "Low" }, ranking.Select(x => x.Resume!.CandidateName).ToArray());
        Assert.Equal("High", (await svc.GetBestMatchAsync(job.Id))!.Resume!.CandidateName);
        Assert.Equal(3, db.MatchResults.Count());   // saved to the database
    }

    [Fact]
    public async Task RerunningMatching_UpdatesRows_InsteadOfDuplicating()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); db.JobDescriptions.Add(job);
        db.Resumes.Add(Samples.Resume("C#", 1));
        await db.SaveChangesAsync();

        var svc = Svc(db);
        await svc.RunMatchingForJobAsync(job.Id);
        await svc.RunMatchingForJobAsync(job.Id);
        Assert.Equal(1, db.MatchResults.Count());
    }

    [Fact]
    public async Task UnknownJob_ThrowsKeyNotFound()
    {
        using var db = TestDb.Create();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Svc(db).RunMatchingForJobAsync(999));
    }

    [Fact]
    public async Task ResultsForOwner_ReturnOnlyThatOwnersResumes()
    {
        using var db = TestDb.Create();
        var job = Samples.Job(); db.JobDescriptions.Add(job);
        db.Resumes.AddRange(Samples.Resume("C#", 1, owner: "a"), Samples.Resume("C#", 1, owner: "b"));
        await db.SaveChangesAsync();
        var svc = Svc(db);
        await svc.RunMatchingForJobAsync(job.Id);
        Assert.Single(await svc.GetResultsForOwnerAsync("a"));
    }
}
