using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Services;

/// <summary>Builds improvement reports. Uses an AI API when "AI:ApiKey" is set, otherwise (or on any failure) a rule-based fallback.</summary>
public class ImprovementService : IImprovementService
{
    private readonly ApplicationDbContext _db;
    private readonly IMatchingService _matching;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<ImprovementService> _logger;

    public ImprovementService(ApplicationDbContext db, IMatchingService matching, IConfiguration config,
        IHttpClientFactory http, ILogger<ImprovementService> logger)
    {
        _db = db; _matching = matching; _config = config; _http = http; _logger = logger;
    }

    public async Task<ImprovementReport> GenerateAsync(int resumeId, int jobId, string requesterId, bool isAdmin)
    {
        var resume = await _db.Resumes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == resumeId)
                     ?? throw new KeyNotFoundException($"Resume {resumeId} was not found.");
        if (!isAdmin && resume.OwnerId != requesterId)
            throw new UnauthorizedAccessException("You can only create reports for your own resumes.");
        var job = await _db.JobDescriptions.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId)
                  ?? throw new KeyNotFoundException($"Job {jobId} was not found.");

        var match = _matching.CalculateScore(resume, job);
        var weak = FindWeakSections(resume);

        var suggestions = await TryAiAsync(resume, job, match, weak);
        var source = "AI";
        if (suggestions is null || suggestions.Count == 0)
        {
            suggestions = BuildRuleBasedSuggestions(resume, job, match, weak);
            source = "Rule-based";
        }

        var report = new ImprovementReport
        {
            ResumeId = resume.Id, JobDescriptionId = job.Id, OwnerId = resume.OwnerId,
            OverallScore = match.OverallScore, MatchedSkills = match.MatchedSkills, MissingSkills = match.MissingSkills,
            WeakSections = string.Join("\n", weak), Suggestions = string.Join("\n", suggestions),
            Source = source, CreatedAt = DateTime.UtcNow
        };
        _db.ImprovementReports.Add(report);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Improvement report {ReportId} created for resume {ResumeId}/job {JobId} via {Source}",
            report.Id, resumeId, jobId, source);
        return report;
    }

    public Task<ImprovementReport?> GetReportAsync(int id) =>
        _db.ImprovementReports.AsNoTracking().Include(r => r.Resume).Include(r => r.JobDescription)
            .FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<ImprovementReport>> GetReportsAsync(string? ownerId)
    {
        var q = _db.ImprovementReports.AsNoTracking().Include(r => r.Resume).Include(r => r.JobDescription).AsQueryable();
        if (ownerId != null) q = q.Where(r => r.OwnerId == ownerId);
        return q.OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    // ---------- rule-based ----------
    internal static List<string> FindWeakSections(Resume r)
    {
        var weak = new List<string>();
        if (TextUtils.SplitList(r.Skills).Count < 5) weak.Add("Skills: fewer than 5 skills detected - add a clear Skills section");
        if (string.IsNullOrWhiteSpace(r.Education)) weak.Add("Education: no Education section detected");
        if (string.IsNullOrWhiteSpace(r.Experience)) weak.Add("Experience: no Experience/Internship section detected");
        if (string.IsNullOrWhiteSpace(r.Projects)) weak.Add("Projects: no Projects section detected");
        if (r.ExtractedText.Length < 600) weak.Add("Overall length: the resume is very short - add more detail");
        if (!System.Text.RegularExpressions.Regex.IsMatch(r.ExtractedText, @"\d+\s*%|\b\d{2,}\b"))
            weak.Add("Impact: no measurable achievements (numbers, percentages) found");
        return weak;
    }

    internal static List<string> BuildRuleBasedSuggestions(Resume r, JobDescription job, MatchResult m, List<string> weak)
    {
        var s = new List<string>();
        foreach (var skill in TextUtils.SplitList(m.MissingSkills))
            s.Add($"Add \"{skill}\" to your Skills section and back it up with a project or experience bullet (learn it first if you have not used it).");
        if (m.ExperienceScore < 100)
            s.Add($"The role asks for {job.ExperienceRequired} year(s) of experience; highlight internships, freelance work and projects to show equivalent exposure.");
        if (m.QualificationScore < 70)
            s.Add($"Make your education match the requirement clearly: \"{job.Qualifications}\".");
        if (m.KeywordScore < 60)
            s.Add($"Mirror the language of the job (\"{job.Title}\") in your summary and project descriptions to pass keyword screening.");
        if (weak.Any(w => w.StartsWith("Projects")))
            s.Add("Add 2-3 projects with the tech stack used and the result achieved.");
        if (weak.Any(w => w.StartsWith("Impact")))
            s.Add("Quantify achievements, for example \"reduced page load time by 30%\" or \"built an API used by 200 users\".");
        if (weak.Any(w => w.StartsWith("Overall")))
            s.Add("Expand the resume to one full page with a short professional summary at the top.");
        if (s.Count == 0)
            s.Add("Your resume already matches this job well. Tailor the summary to the company and keep the formatting clean.");
        return s;
    }

    // ---------- AI ----------
    private async Task<List<string>?> TryAiAsync(Resume resume, JobDescription job, MatchResult match, List<string> weak)
    {
        var apiKey = _config["AI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey)) return null;

        try
        {
            var prompt = new StringBuilder()
                .AppendLine("You are a career coach. Give 5 to 8 concrete, personalised suggestions to improve this resume for the job.")
                .AppendLine("Reply ONLY with lines that start with \"- \". No intro or outro.")
                .AppendLine($"JOB: {job.Title} at {job.CompanyName}")
                .AppendLine($"REQUIRED SKILLS: {job.RequiredSkills}")
                .AppendLine($"QUALIFICATIONS: {job.Qualifications}")
                .AppendLine($"EXPERIENCE REQUIRED: {job.ExperienceRequired} years")
                .AppendLine($"MATCHED SKILLS: {match.MatchedSkills}")
                .AppendLine($"MISSING SKILLS: {match.MissingSkills}")
                .AppendLine($"WEAK SECTIONS: {string.Join("; ", weak)}")
                .AppendLine("RESUME TEXT:")
                .AppendLine(resume.ExtractedText.Length > 4000 ? resume.ExtractedText[..4000] : resume.ExtractedText)
                .ToString();

            var request = new HttpRequestMessage(HttpMethod.Post, _config["AI:Endpoint"] ?? "https://api.anthropic.com/v1/messages")
            {
                Content = JsonContent.Create(new
                {
                    model = _config["AI:Model"] ?? "claude-sonnet-5-5",
                    max_tokens = 800,
                    messages = new[] { new { role = "user", content = prompt } }
                })
            };
            request.Headers.Add("x-api-key", apiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");

            var response = await _http.CreateClient("ai").SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI API returned {Status}; using rule-based fallback", (int)response.StatusCode);
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? "";
            return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(l => l.StartsWith("- ") || l.StartsWith("* "))
                .Select(l => l[2..].Trim()).Where(l => l.Length > 0).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI suggestion call failed; using rule-based fallback");
            return null;
        }
    }
}
