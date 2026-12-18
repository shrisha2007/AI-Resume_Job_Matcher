using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ResumeJobMatcher.Options;
using ResumeJobMatcher.Services;

namespace ResumeJobMatcher.Tests;

public class ResumeServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "resume-tests-" + Guid.NewGuid().ToString("N"));
    private static readonly byte[] PdfBytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 fake content");

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private ResumeService Svc(ResumeJobMatcher.Data.ApplicationDbContext db, FakePdfExtractor? ex = null, long max = 5_000_000) =>
        new(db, ex ?? new FakePdfExtractor(), new ResumeParser(),
            Microsoft.Extensions.Options.Options.Create(new StorageOptions { RootPath = _dir, MaxFileSizeBytes = max }),
            NullLogger<ResumeService>.Instance);

    [Fact]
    public async Task Upload_ValidPdf_SavesRecordAndFile_AndParsesFields()
    {
        using var db = TestDb.Create();
        var result = await Svc(db).UploadAsync("cv.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1");

        Assert.True(result.Success);
        Assert.Equal("John Doe", result.Resume!.CandidateName);
        Assert.Contains("C#", result.Resume.Skills);
        Assert.Equal(2, result.Resume.ExperienceYears);
        Assert.Single(db.Resumes);
        Assert.True(File.Exists(Path.Combine(_dir, result.Resume.StoredFileName)));
        Assert.NotEqual("cv.pdf", result.Resume.StoredFileName);   // random on-disk name
    }

    [Theory]
    [InlineData("cv.docx", "application/pdf")]
    [InlineData("cv.pdf", "text/plain")]
    public async Task Upload_RejectsWrongExtensionOrContentType(string name, string type)
    {
        using var db = TestDb.Create();
        var r = await Svc(db).UploadAsync(name, type, new MemoryStream(PdfBytes), "u1");
        Assert.False(r.Success);
        Assert.Empty(db.Resumes);
    }

    [Fact]
    public async Task Upload_RejectsFileWithoutPdfSignature()
    {
        using var db = TestDb.Create();
        var r = await Svc(db).UploadAsync("cv.pdf", "application/pdf", new MemoryStream("hello world"u8.ToArray()), "u1");
        Assert.False(r.Success);
    }

    [Fact]
    public async Task Upload_RejectsEmptyAndOversizedFiles()
    {
        using var db = TestDb.Create();
        Assert.False((await Svc(db).UploadAsync("a.pdf", "application/pdf", new MemoryStream(), "u1")).Success);
        Assert.False((await Svc(db, max: 10).UploadAsync("a.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1")).Success);
    }

    [Fact]
    public async Task Upload_RejectsUnreadableOrEmptyTextPdf()
    {
        using var db = TestDb.Create();
        Assert.False((await Svc(db, new FakePdfExtractor { Throw = true }).UploadAsync("a.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1")).Success);
        Assert.False((await Svc(db, new FakePdfExtractor { Text = "   " }).UploadAsync("a.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1")).Success);
        Assert.Empty(db.Resumes);
    }

    [Fact]
    public async Task Upload_StripsDirectoryPartsFromFileName()
    {
        using var db = TestDb.Create();
        var r = await Svc(db).UploadAsync("../../evil.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1");
        Assert.Equal("evil.pdf", r.Resume!.FileName);
    }

    [Fact]
    public async Task Access_IsLimitedToOwnerAndAdmin()
    {
        using var db = TestDb.Create();
        var svc = Svc(db);
        var resume = (await svc.UploadAsync("cv.pdf", "application/pdf", new MemoryStream(PdfBytes), "owner")).Resume!;

        Assert.True(svc.CanAccess(resume, "owner", false));
        Assert.True(svc.CanAccess(resume, "someone-else", true));
        Assert.False(svc.CanAccess(resume, "someone-else", false));
    }

    [Fact]
    public async Task Delete_RemovesRecordAndFile_OnlyForAuthorizedUsers()
    {
        using var db = TestDb.Create();
        var svc = Svc(db);
        var resume = (await svc.UploadAsync("cv.pdf", "application/pdf", new MemoryStream(PdfBytes), "owner")).Resume!;
        var path = Path.Combine(_dir, resume.StoredFileName);

        Assert.False(await svc.DeleteAsync(resume.Id, "intruder", false));
        Assert.True(File.Exists(path));

        Assert.True(await svc.DeleteAsync(resume.Id, "owner", false));
        Assert.False(File.Exists(path));
        Assert.Empty(db.Resumes);
    }

    [Fact]
    public async Task ListByOwner_ReturnsOnlyOwnResumes()
    {
        using var db = TestDb.Create();
        var svc = Svc(db);
        await svc.UploadAsync("a.pdf", "application/pdf", new MemoryStream(PdfBytes), "u1");
        await svc.UploadAsync("b.pdf", "application/pdf", new MemoryStream(PdfBytes), "u2");
        Assert.Single(await svc.GetForOwnerAsync("u1"));
        Assert.Equal(2, (await svc.GetAllAsync()).Count);
    }
}

public class ResumeParserTests
{
    [Fact]
    public void Parse_FindsSections_Name_AndYears()
    {
        var text = "Jane Smith\njane@mail.com\nSkills:\nLanguages: Python, C, C#\nEducation\nBCA, 2024\nWork Experience\nIntern 2022 - 2024\nProjects\nChat app";
        var p = new ResumeParser().Parse(text, "fallback");

        Assert.Equal("Jane Smith", p.Name);
        Assert.Contains("Python", p.Skills);
        Assert.Contains("BCA", p.Education);
        Assert.Contains("Intern", p.Experience);
        Assert.Contains("Chat app", p.Projects);
        Assert.Equal(2, p.ExperienceYears);
    }

    [Fact]
    public void Parse_UsesFileNameWhenNoNameFound()
    {
        var p = new ResumeParser().Parse("12345\n@@@", "john_doe-cv");
        Assert.Equal("john doe cv", p.Name);
    }

    [Fact]
    public void Parse_PrefersExplicitYearsStatement()
    {
        Assert.Equal(5, new ResumeParser().Parse("A Person\n5+ years of experience in C#", "x").ExperienceYears);
    }
}
