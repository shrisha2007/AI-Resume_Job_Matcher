using System.Text;
using ResumeJobMatcher.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ResumeJobMatcher.Services;

/// <summary>PDF text extraction with PdfPig (pure C#, no native dependencies).</summary>
public class PdfPigTextExtractor : IPdfTextExtractor
{
    public string ExtractText(byte[] pdfBytes)
    {
        using var document = PdfDocument.Open(pdfBytes);
        var sb = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            // Content-order extraction keeps line breaks, which the section parser relies on.
            sb.AppendLine(ContentOrderTextExtractor.GetText(page));
        }
        return sb.ToString();
    }
}
