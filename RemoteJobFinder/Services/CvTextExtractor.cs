using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Http;
using UglyToad.PdfPig;

namespace RemoteJobFinder.Services;

public class CvParseException : Exception
{
    public CvParseException(string message) : base(message) { }
}

public class CvTextExtractor
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private const int MaxPages = 10;
    private const int MaxChars = 12000;   // same limit as the review/cover letter requests
    private static readonly string[] Allowed = { ".pdf", ".docx", ".txt" };

    public async Task<(string Text, bool Truncated)> ExtractAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
            throw new CvParseException("The file is empty.");
        if (file.Length > MaxBytes)
            throw new CvParseException("The file is too large (maximum 5 MB).");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Allowed.Contains(ext))
            throw new CvParseException("Only PDF, DOCX and TXT files are supported.");

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        ms.Position = 0;

        string text;
        try
        {
            text = ext switch
            {
                ".pdf" => ExtractPdf(ms, bytes),
                ".docx" => ExtractDocx(ms, bytes),
                _ => Encoding.UTF8.GetString(bytes)
            };
        }
        catch (CvParseException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new CvParseException("Could not read this file. It may be damaged or password-protected.");
        }

        text = Normalize(text);

        if (text.Length < 50)
            throw new CvParseException(
                "Not enough text found. If your CV is a scanned image, please upload a text-based PDF, DOCX or TXT file.");

        var truncated = text.Length > MaxChars;
        if (truncated) text = text[..MaxChars];

        return (text, truncated);
    }

    private static string ExtractPdf(Stream stream, byte[] bytes)
    {
        // a real PDF starts with "%PDF"
        if (bytes.Length < 4 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46)
            throw new CvParseException("This file is not a valid PDF.");

        using var pdf = PdfDocument.Open(stream);
        var sb = new StringBuilder();
        foreach (var page in pdf.GetPages().Take(MaxPages))
            sb.AppendLine(page.Text);
        return sb.ToString();
    }

    private static string ExtractDocx(Stream stream, byte[] bytes)
    {
        // a DOCX is a zip file, which starts with "PK"
        if (bytes.Length < 2 || bytes[0] != 0x50 || bytes[1] != 0x4B)
            throw new CvParseException("This file is not a valid DOCX.");

        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null) return "";

        return string.Join("\n", body.Descendants<Paragraph>().Select(p => p.InnerText));
    }

    private static string Normalize(string text)
    {
        text = text.TrimStart('\uFEFF')
                   .Replace("\r\n", "\n")
                   .Replace('\r', '\n')
                   .Replace('\0', ' ');
        text = Regex.Replace(text, @"[ \t]+", " ");
        text = Regex.Replace(text, @"\n{3,}", "\n\n");
        return text.Trim();
    }
}