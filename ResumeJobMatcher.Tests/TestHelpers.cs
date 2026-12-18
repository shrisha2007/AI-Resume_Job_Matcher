using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Tests;

public static class TestDb
{
    /// <summary>Fresh isolated in-memory database per test.</summary>
    public static ApplicationDbContext Create() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}

public static class Samples
{
    public static JobDescription Job(string skills = "C#, SQL, ASP.NET Core", int years = 2,
        string qualifications = "Bachelor Computer Science", string title = "Backend Developer", string details = "Build APIs") =>
        new() { Title = title, CompanyName = "Contoso", RequiredSkills = skills, Qualifications = qualifications, ExperienceRequired = years, Details = details };

    public static Resume Resume(string skills, int years, string education = "Bachelor of Computer Science", string owner = "user1", string name = "Test Candidate") =>
        new()
        {
            OwnerId = owner, FileName = "cv.pdf", StoredFileName = "x.pdf", CandidateName = name,
            Skills = skills, Education = education, Experience = "", Projects = "", ExperienceYears = years,
            ExtractedText = $"{name}\n{skills}\n{education}"
        };
}

public class FakePdfExtractor : IPdfTextExtractor
{
    public string Text { get; set; } = "John Doe\nSkills\nC#, SQL, Git\nEducation\nBCA Bachelor of Computer Applications\nExperience\n2 years as developer\nProjects\nResume Matcher";
    public bool Throw { get; set; }
    public string ExtractText(byte[] pdfBytes) => Throw ? throw new InvalidOperationException("bad pdf") : Text;
}

public class FakeHttpClientFactory : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new();
}

public static class Factory
{
    public static IConfiguration EmptyConfig() => new ConfigurationBuilder().Build();
}
