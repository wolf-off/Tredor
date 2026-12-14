using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace SubjectApi.Util;

public static class FileTextExtractor
{
    public static string ExtractText(byte[] content, string contentType, string fileName)
    {
        if (IsPdf(contentType, fileName))
        {
            return ExtractPdfText(content);
        }

        if (IsDocx(contentType, fileName))
        {
            return ExtractDocxText(content);
        }

        return DecodeText(content);
    }

    private static bool IsPdf(string contentType, string fileName) =>
        contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase)
        || fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private static bool IsDocx(string contentType, string fileName) =>
        contentType.Contains("wordprocessingml", StringComparison.OrdinalIgnoreCase)
        || fileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);

    private static string ExtractPdfText(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var document = PdfDocument.Open(stream);

        var sb = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            sb.AppendLine(page.Text);
        }

        return sb.ToString();
    }

    private static string ExtractDocxText(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var document = WordprocessingDocument.Open(stream, false);

        var docxBody = document.MainDocumentPart?.Document?.Body;
        if (docxBody is null)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (var paragraph in docxBody.Elements<Paragraph>())
        {
            sb.AppendLine(paragraph.InnerText);
        }

        return sb.ToString();
    }

    private static string DecodeText(byte[] content)
    {
        try
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return utf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(content);
        }
    }
}
