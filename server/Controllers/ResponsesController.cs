using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api")]
public class ResponsesController(AppDbContext db) : ControllerBase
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
                    r.Student!.FullName,
                    previewByResponse.TryGetValue(r.Id, out var p) ? p : r.EmailSubject,
                    ErrorStatus(r.SendStatus, r.ParseError, r.FormationError, r.SendingError),
                    r.ReceivedAt)).ToList()))
            .ToList();

        return Ok(groups);
    }

    [HttpGet("responses/{id:long}")]
    public async Task<ActionResult<ResponseDetailDto>> GetById(long id)
    {
        var response = await db.Responses
            .Include(r => r.Student)
            .Include(r => r.Artifacts).ThenInclude(a => a.RequiredBlock)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (response is null)
        {
            return NotFound();
        }

        var dto = new ResponseDetailDto(
            response.Id,
            response.Student!.FullName,
            response.Student.Email,
            response.EmailSubject,
            response.ReceivedAt,
            response.Remarks,
            response.Notes,
            ErrorStatus(response.SendStatus, response.ParseError, response.FormationError, response.SendingError),
            response.ParseError,
            response.FormationError,
            response.SendingError,
            response.SendStatus,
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
}
