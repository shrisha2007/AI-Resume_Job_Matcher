using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ResumeJobMatcher.Data;
using ResumeJobMatcher.Interfaces;
using ResumeJobMatcher.Models;
using ResumeJobMatcher.Options;

namespace ResumeJobMatcher.Services;

public class ResumeService : IResumeService
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "application/x-pdf", "application/octet-stream"
    };

    private readonly ApplicationDbContext _db;
    private readonly IPdfTextExtractor _extractor;
    private readonly IResumeParser _parser;
    private readonly StorageOptions _options;
    private readonly ILogger<ResumeService> _logger;

    public ResumeService(ApplicationDbContext db, IPdfTextExtractor extractor, IResumeParser parser,
        IOptions<StorageOptions> options, ILogger<ResumeService> logger)
    {
        _db = db;
        _extractor = extractor;
        _parser = parser;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ResumeUploadResult> UploadAsync(string fileName, string? contentType, Stream content, string ownerId)
    {
        var safeName = Path.GetFileName(fileName ?? string.Empty);

        // 1) Validate name / type
        if (string.IsNullOrWhiteSpace(safeName) || !safeName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return Fail("Only .pdf files are allowed.");
        if (!string.IsNullOrEmpty(contentType) && !AllowedContentTypes.Contains(contentType))
            return Fail("Invalid content type. Please upload a PDF file.");

        // 2) Validate size / signature
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms);
        var bytes = ms.ToArray();
        if (bytes.Length == 0) return Fail("The file is empty.");
        if (bytes.Length > _options.MaxFileSizeBytes)
            return Fail($"File is too large (max {_options.MaxFileSizeBytes / (1024 * 1024)} MB).");
        if (!HasPdfSignature(bytes)) return Fail("The file is not a valid PDF document.");

        // 3) Extract text
        string text;
        try { text = _extractor.ExtractText(bytes); }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PDF extraction failed for {FileName}", safeName);
            return Fail("The PDF could not be read. It may be corrupted or password protected.");
        }
        if (string.IsNullOrWhiteSpace(text))
            return Fail("No text could be extracted (scanned/image-only PDFs are not supported).");

        // 4) Parse + store
        var parsed = _parser.Parse(text, Path.GetFileNameWithoutExtension(safeName));
        Directory.CreateDirectory(_options.RootPath);
        var storedName = $"{Guid.NewGuid():N}.pdf";   // random name: never trust the user's file name on disk
        var fullPath = Path.Combine(_options.RootPath, storedName);
        await File.WriteAllBytesAsync(fullPath, bytes);

        var resume = new Resume
        {
            OwnerId = ownerId, FileName = safeName, StoredFileName = storedName,
            CandidateName = parsed.Name, Skills = parsed.Skills, Education = parsed.Education,
            Experience = parsed.Experience, Projects = parsed.Projects,
            ExperienceYears = parsed.ExperienceYears, ExtractedText = text, UploadedAt = DateTime.UtcNow
        };

        try
        {
            _db.Resumes.Add(resume);
            await _db.SaveChangesAsync();
        }
        catch
        {
            if (File.Exists(fullPath)) File.Delete(fullPath);   // don't leave orphan files
            throw;
        }

        _logger.LogInformation("Resume {ResumeId} uploaded by {OwnerId} ({FileName}, {Size} bytes)",
            resume.Id, ownerId, safeName, bytes.Length);
        return new ResumeUploadResult(true, null, resume);

        static ResumeUploadResult Fail(string error) => new(false, error, null);
    }

    public Task<List<Resume>> GetAllAsync() =>
        _db.Resumes.AsNoTracking().OrderByDescending(r => r.UploadedAt).ToListAsync();

    public Task<List<Resume>> GetForOwnerAsync(string ownerId) =>
        _db.Resumes.AsNoTracking().Where(r => r.OwnerId == ownerId).OrderByDescending(r => r.UploadedAt).ToListAsync();

    public Task<Resume?> GetByIdAsync(int id) => _db.Resumes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

    public bool CanAccess(Resume resume, string userId, bool isAdmin) => isAdmin || resume.OwnerId == userId;

    public async Task<bool> DeleteAsync(int id, string userId, bool isAdmin)
    {
        var resume = await _db.Resumes.FirstOrDefaultAsync(r => r.Id == id);
        if (resume is null || !CanAccess(resume, userId, isAdmin)) return false;

        var reports = await _db.ImprovementReports.Where(r => r.ResumeId == id).ToListAsync();
        _db.ImprovementReports.RemoveRange(reports);
        _db.Resumes.Remove(resume);   // match results removed by cascade
        await _db.SaveChangesAsync();

        var path = ResolvePath(resume.StoredFileName);
        if (File.Exists(path)) File.Delete(path);
        _logger.LogInformation("Resume {ResumeId} deleted by {UserId}", id, userId);
        return true;
    }

    public Stream OpenFile(Resume resume)
    {
        var path = ResolvePath(resume.StoredFileName);
        if (!File.Exists(path)) throw new FileNotFoundException("Stored resume file was not found.");
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public Task<int> CountAsync() => _db.Resumes.CountAsync();

    private string ResolvePath(string storedName) => Path.Combine(_options.RootPath, Path.GetFileName(storedName)); // blocks path traversal

    private static bool HasPdfSignature(byte[] b) =>
        b.Length >= 5 && b[0] == (byte)'%' && b[1] == (byte)'P' && b[2] == (byte)'D' && b[3] == (byte)'F' && b[4] == (byte)'-';
}
