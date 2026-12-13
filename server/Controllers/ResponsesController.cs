using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api")]
public class ResponsesController(AppDbContext db, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<IEnumerable<PendingSubjectGroupDto>>> Dashboard()
    {
        var pending = await db.Responses
            .Include(r => r.Student)
            .Include(r => r.Work).ThenInclude(w => w!.Subject)
            .Where(r => r.SendStatus != SendStatus.sent
                || r.ParseError != null
                || r.FormationError != null
                || r.SendingError != null)
            .OrderBy(r => r.ReceivedAt)
            .ToListAsync();

        var ids = pending.Select(r => r.Id).ToList();

        var previews = await db.ResponseArtifacts
            .Where(a => ids.Contains(a.ResponseId) && a.Type == BlockType.text)
            .OrderBy(a => a.Id)
            .Select(a => new { a.ResponseId, a.TextContent })
            .ToListAsync();

        var previewByResponse = previews
            .GroupBy(a => a.ResponseId)
            .ToDictionary(g => g.Key, g => FirstLine(g.First().TextContent));

        var groups = pending
            .GroupBy(r => new { r.Work!.SubjectId, SubjectName = r.Work.Subject!.Name })
            .OrderBy(g => g.Key.SubjectName)
            .Select(g => new PendingSubjectGroupDto(
                g.Key.SubjectId,
                g.Key.SubjectName,
                g.Select(r => new PendingResponseDto(
                    r.Id,
                    g.Key.SubjectId,
                    g.Key.SubjectName,
                    r.Student?.FullName ?? r.SenderName ?? r.SenderEmail,
                    previewByResponse.TryGetValue(r.Id, out var p) ? p : r.EmailSubject,
                    ErrorStatus(r.SendStatus, r.ParseError, r.FormationError, r.SendingError),
                    r.ReceivedAt,
                    r.Student != null)).ToList()))
            .ToList();

        return Ok(groups);
    }

    [HttpGet("responses/{id:long}")]
    public async Task<ActionResult<ResponseDetailDto>> GetById(long id)
    {
        var response = await db.Responses
            .Include(r => r.Student)
            .Include(r => r.Work)
            .Include(r => r.Artifacts).ThenInclude(a => a.RequiredBlock)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (response is null)
        {
            return NotFound();
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == response.WorkId)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
            .ToListAsync();

        var valueByFieldId = response.StudentId is null
            ? new Dictionary<long, string>()
            : await db.WorkKeyFieldValues
                .Where(v => v.WorkId == response.WorkId && v.StudentId == response.StudentId)
                .ToDictionaryAsync(v => v.KeyFieldId, v => v.Value);

        var keyFieldDtos = keyFields
            .Select(f => new ResponseKeyFieldDto(
                f.Id,
                f.Name,
                valueByFieldId.TryGetValue(f.Id, out var value) ? value : null))
            .ToList();

        var dto = new ResponseDetailDto(
            response.Id,
            response.Student?.FullName ?? response.SenderName,
            response.Student?.Email ?? response.SenderEmail,
            response.EmailSubject,
            response.ReceivedAt,
            response.Remarks,
            response.Notes,
            ErrorStatus(response.SendStatus, response.ParseError, response.FormationError, response.SendingError),
            response.ParseError,
            response.FormationError,
            response.SendingError,
            response.SendStatus,
            response.WorkId,
            response.Work!.SubjectId,
            response.Work.Title,
            keyFieldDtos,
            response.Artifacts.Select(a => new ArtifactDto(
                a.Id,
                a.RequiredBlock?.Name ?? string.Empty,
                a.Type,
                a.Source,
                a.TextContent,
                a.AttachmentName,
                a.ZipName,
                a.ZipInnerPath,
                a.RepoUrl,
                a.RepoFilePath,
                a.CommitRef,
                a.Language,
                a.ParseStatus,
                a.ParseError)).ToList());

        return Ok(dto);
    }

    [HttpGet("responses/{id:long}/email")]
    public async Task<ActionResult<ResponseEmailDto>> GetEmail(long id)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null || string.IsNullOrEmpty(response.EmlPath))
        {
            return NotFound();
        }

        var fullPath = Path.GetFullPath(Path.Combine(WorksBaseDir(), response.EmlPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var message = await MimeMessage.LoadAsync(fullPath);

        var text = message.TextBody;
        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            text = Regex.Replace(message.HtmlBody, "<[^>]+>", " ")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&nbsp;", " ")
                .Replace("&amp;", "&");
        }

        var attachments = message.Attachments
            .OfType<MimePart>()
            .Select(p => new EmailAttachmentDto(
                p.FileName ?? "attachment",
                p.ContentType.MimeType,
                ContentLength(p)))
            .ToList();

        return Ok(new ResponseEmailDto(text ?? string.Empty, attachments));
    }

    [HttpGet("responses/{id:long}/email/attachments/{index:int}")]
    public async Task<IActionResult> GetEmailAttachment(long id, int index)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null || string.IsNullOrEmpty(response.EmlPath))
        {
            return NotFound();
        }

        var fullPath = Path.GetFullPath(Path.Combine(WorksBaseDir(), response.EmlPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var message = await MimeMessage.LoadAsync(fullPath);
        var part = message.Attachments.OfType<MimePart>().ElementAtOrDefault(index);
        if (part is null)
        {
            return NotFound();
        }

        using var content = part.Content?.Open();
        if (content is null)
        {
            return NotFound();
        }

        var memory = new MemoryStream();
        await content.CopyToAsync(memory);
        memory.Position = 0;

        var contentType = part.ContentType.MimeType;
        if (!string.IsNullOrWhiteSpace(part.ContentType.Charset))
        {
            contentType = $"{contentType}; charset={part.ContentType.Charset}";
        }

        return File(memory, contentType);
    }

    [HttpPost("responses/{id:long}/reply")]
    public async Task<IActionResult> Reply(long id, [FromBody] ReplyDto dto)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null)
        {
            return NotFound();
        }

        response.Remarks = dto.Remarks;
        response.Notes = dto.Notes;
        response.SendStatus = SendStatus.sent;
        response.SentAt = DateTimeOffset.UtcNow;
        response.FormationError = null;
        response.SendingError = null;

        await db.SaveChangesAsync();

        return NoContent();
    }

    private static string ErrorStatus(SendStatus sendStatus, string? parseError, string? formationError, string? sendingError)
    {
        if (parseError != null)
        {
            return "ошибка разбора";
        }

        if (formationError != null)
        {
            return "ошибка формирования";
        }

        if (sendingError != null)
        {
            return "ошибка отправки";
        }

        return sendStatus == SendStatus.sent ? "отправлено" : "ожидает ответа";
    }

    private static string FirstLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                return trimmed;
            }
        }

        return string.Empty;
    }

    private string WorksBaseDir() =>
        Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "Data", "Works"));

    private static long ContentLength(MimePart part)
    {
        try
        {
            using var stream = part.Content?.Open();
            if (stream is null || !stream.CanSeek)
            {
                return 0;
            }

            return stream.Length;
        }
        catch
        {
            return 0;
        }
    }
}
