using Microsoft.Extensions.Logging.Abstractions;
using ResumeJobMatcher.Services;

namespace ResumeJobMatcher.Tests;

public class JobServiceTests
{
    [Fact]
    public async Task Create_Get_Update_Delete_WorkEndToEnd()
    {
        using var db = TestDb.Create();
        var svc = new JobService(db, NullLogger<JobService>.Instance);

        var created = await svc.CreateAsync(Samples.Job());
        Assert.True(created.Id > 0);
        Assert.Equal("Backend Developer", (await svc.GetByIdAsync(created.Id))!.Title);

        var update = Samples.Job(title: "Senior Developer"); update.Id = created.Id;
        Assert.True(await svc.UpdateAsync(update));
        Assert.Equal("Senior Developer", (await svc.GetByIdAsync(created.Id))!.Title);

        Assert.True(await svc.DeleteAsync(created.Id));
        Assert.Null(await svc.GetByIdAsync(created.Id));
        Assert.Equal(0, await svc.CountAsync());
    }

    [Fact]
    public async Task UpdateAndDelete_ReturnFalse_ForMissingJob()
    {
        using var db = TestDb.Create();
        var svc = new JobService(db, NullLogger<JobService>.Instance);
        var j = Samples.Job(); j.Id = 42;
        Assert.False(await svc.UpdateAsync(j));
        Assert.False(await svc.DeleteAsync(42));
    }

    [Fact]
    public async Task Search_FiltersByTitleCompanyOrSkill()
    {
        using var db = TestDb.Create();
        var svc = new JobService(db, NullLogger<JobService>.Instance);
        await svc.CreateAsync(Samples.Job(title: ".NET Dev", skills: "C#"));
        await svc.CreateAsync(Samples.Job(title: "Python Dev", skills: "Python"));

        Assert.Single(await svc.GetAllAsync("Python"));
        Assert.Equal(2, (await svc.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Delete_AlsoRemovesRelatedImprovementReports()
    {
        using var db = TestDb.Create();
        var svc = new JobService(db, NullLogger<JobService>.Instance);
        var job = await svc.CreateAsync(Samples.Job());
        db.ImprovementReports.Add(new ResumeJobMatcher.Models.ImprovementReport { JobDescriptionId = job.Id, ResumeId = 1, OwnerId = "u" });
        await db.SaveChangesAsync();

        await svc.DeleteAsync(job.Id);
        Assert.Empty(db.ImprovementReports);
    }
}
