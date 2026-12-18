using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;

namespace ResumeJobMatcher.Services;

/// <summary>Generates downloadable PDF analysis reports with QuestPDF (Community licence).</summary>
public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    private readonly IMatchingService _matching;

    static ReportService() => QuestPDF.Settings.License = LicenseType.Community;

    public ReportService(ApplicationDbContext db, IMatchingService matching)
    {
        _db = db;
        _matching = matching;
    }

    public async Task<byte[]> GenerateJobRankingReportAsync(int jobId)
    {
        var job = await _db.JobDescriptions.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId)
                  ?? throw new KeyNotFoundException($"Job {jobId} was not found.");
        var results = await _matching.GetRankingAsync(jobId);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(10));

            page.Header().Column(c =>
            {
                c.Item().Text("Resume Matching Analysis Report").FontSize(20).Bold();
                c.Item().Text($"{job.Title} - {job.CompanyName}").FontSize(12);
                c.Item().Text($"Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC").FontSize(8);
            });

            page.Content().PaddingVertical(10).Column(c =>
            {
                c.Spacing(8);
                c.Item().Text($"Required skills: {job.RequiredSkills}");
                c.Item().Text($"Qualifications: {job.Qualifications} | Experience: {job.ExperienceRequired} yr(s)");
                if (results.Count > 0)
                    c.Item().Text($"Best match: {results[0].Resume?.CandidateName} ({results[0].OverallScore}%)").Bold();
                else
                    c.Item().Text("No matching results yet. Run matching first.");

                c.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(28); cd.RelativeColumn(2); cd.ConstantColumn(55);
                        cd.ConstantColumn(50); cd.ConstantColumn(50); cd.ConstantColumn(50); cd.RelativeColumn(3);
                    });
                    t.Header(h =>
                    {
                        foreach (var title in new[] { "#", "Candidate", "Overall", "Skills", "Exp.", "Keywords", "Missing skills" })
                            h.Cell().Background(Colors.Grey.Lighten2).Padding(3).Text(title).Bold();
                    });
                    var rank = 1;
                    foreach (var r in results)
                    {
                        t.Cell().Padding(3).Text(rank++.ToString());
                        t.Cell().Padding(3).Text(r.Resume?.CandidateName ?? "-");
                        t.Cell().Padding(3).Text($"{r.OverallScore}%").Bold();
                        t.Cell().Padding(3).Text($"{r.SkillScore}%");
                        t.Cell().Padding(3).Text($"{r.ExperienceScore}%");
                        t.Cell().Padding(3).Text($"{r.KeywordScore}%");
                        t.Cell().Padding(3).Text(string.IsNullOrWhiteSpace(r.MissingSkills) ? "None" : r.MissingSkills);
                    }
                });
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("Page "); x.CurrentPageNumber(); x.Span(" / "); x.TotalPages();
            });
        })).GeneratePdf();
    }

    public async Task<byte[]> GenerateCandidateReportAsync(string ownerId, string candidateLabel)
    {
        var results = await _matching.GetResultsForOwnerAsync(ownerId);
        var reports = await _db.ImprovementReports.AsNoTracking().Include(r => r.JobDescription)
            .Where(r => r.OwnerId == ownerId).OrderByDescending(r => r.CreatedAt).ToListAsync();

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(t => t.FontSize(10));

            page.Header().Column(c =>
            {
                c.Item().Text("My Resume Analysis Report").FontSize(20).Bold();
                c.Item().Text($"{candidateLabel} - generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC").FontSize(8);
            });

            page.Content().PaddingVertical(10).Column(c =>
            {
                c.Spacing(6);
                c.Item().Text("Matching results").FontSize(14).Bold();
                if (results.Count == 0) c.Item().Text("No matching results yet.");
                foreach (var r in results)
                {
                    c.Item().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(6).Column(cc =>
                    {
                        cc.Item().Text($"{r.JobDescription?.Title} ({r.JobDescription?.CompanyName}) - {r.OverallScore}%").Bold();
                        cc.Item().Text($"Skills {r.SkillScore}% | Qualifications {r.QualificationScore}% | Experience {r.ExperienceScore}% | Keywords {r.KeywordScore}%");
                        cc.Item().Text($"Matched: {(string.IsNullOrWhiteSpace(r.MatchedSkills) ? "-" : r.MatchedSkills)}");
                        cc.Item().Text($"Missing: {(string.IsNullOrWhiteSpace(r.MissingSkills) ? "None" : r.MissingSkills)}");
                    });
                }

                c.Item().PaddingTop(8).Text("Improvement suggestions").FontSize(14).Bold();
                if (reports.Count == 0) c.Item().Text("No improvement reports yet.");
                foreach (var rep in reports)
                {
                    c.Item().Column(cc =>
                    {
                        cc.Item().Text($"{rep.JobDescription?.Title} - {rep.CreatedAt:yyyy-MM-dd} ({rep.Source})").Bold();
                        foreach (var line in rep.Suggestions.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                            cc.Item().Text($"• {line.Trim()}");
                    });
                }
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("Page "); x.CurrentPageNumber(); x.Span(" / "); x.TotalPages();
            });
        })).GeneratePdf();
    }
}
