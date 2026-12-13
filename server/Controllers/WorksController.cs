using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
public class WorksController(AppDbContext db) : ControllerBase
{
    [HttpGet("api/subjects/{subjectId:long}/works")]
    public async Task<ActionResult<IEnumerable<WorkDto>>> GetBySubject(long subjectId)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var works = await db.Works
            .Where(w => w.SubjectId == subjectId)
            .OrderBy(w => w.DueAt)
            .Select(w => ToDto(w))
            .ToListAsync();

        return Ok(works);
    }

    [HttpPost("api/subjects/{subjectId:long}/works")]
    public async Task<ActionResult<WorkDto>> Create(long subjectId, [FromBody] WorkUpsertDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var work = new Work
        {
            SubjectId = subjectId,
            Type = dto.Type,
            Title = dto.Title.Trim(),
            Statement = dto.Statement,
            HowToCheck = dto.HowToCheck,
            DueAt = dto.DueAt,
            EmailSubjectKeyword = dto.EmailSubjectKeyword.Trim(),
            Sync = dto.Sync,
            Description = dto.Description
        };

        db.Works.Add(work);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = work.Id }, ToDto(work));
    }

    [HttpGet("api/works/{id:long}")]
    public async Task<ActionResult<WorkDto>> GetById(long id)
    {
        var work = await db.Works.FindAsync(id);
        if (work is null)
        {
            return NotFound();
        }

        return Ok(ToDto(work));
    }

    [HttpPut("api/works/{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] WorkUpsertDto dto)
    {
        var work = await db.Works.FindAsync(id);
        if (work is null)
        {
            return NotFound();
        }

        work.Type = dto.Type;
        work.Title = dto.Title.Trim();
        work.Statement = dto.Statement;
        work.HowToCheck = dto.HowToCheck;
        work.DueAt = dto.DueAt;
        work.EmailSubjectKeyword = dto.EmailSubjectKeyword.Trim();
        work.Sync = dto.Sync;
        work.Description = dto.Description;

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("api/works/{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var work = await db.Works.FindAsync(id);
        if (work is null)
        {
            return NotFound();
        }

        db.Works.Remove(work);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static WorkDto ToDto(Work w) =>
        new(w.Id, w.SubjectId, w.Type, w.Title, w.Statement, w.HowToCheck, w.DueAt, w.EmailSubjectKeyword, w.Sync, w.Description, w.CreatedAt);
}
