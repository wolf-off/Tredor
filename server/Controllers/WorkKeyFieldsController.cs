using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
public class WorkKeyFieldsController(AppDbContext db) : ControllerBase
{
    [HttpGet("api/works/{workId:long}/key-fields")]
    public async Task<ActionResult<IEnumerable<WorkKeyFieldListItemDto>>> GetByWork(long workId)
    {
        var work = await db.Works.FindAsync(workId);
        if (work is null)
        {
            return NotFound();
        }

        var totalStudents = await db.Enrollments.CountAsync(e => e.SubjectId == work.SubjectId);

        var fields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync();

        var assignedCounts = await db.WorkKeyFieldValues
            .Where(v => v.WorkId == workId)
            .GroupBy(v => v.KeyFieldId)
            .Select(g => new { KeyFieldId = g.Key, Count = g.Count() })
            .ToListAsync();

        var assignedMap = assignedCounts.ToDictionary(a => a.KeyFieldId, a => a.Count);

        var result = fields.Select(f => new WorkKeyFieldListItemDto(
            f.Id,
            f.Name,
            f.Description,
            assignedMap.TryGetValue(f.Id, out var c) ? c : 0,
            totalStudents)).ToList();

        return Ok(result);
    }

    [HttpPost("api/works/{workId:long}/key-fields")]
    public async Task<ActionResult<WorkKeyFieldDto>> Create(long workId, [FromBody] WorkKeyFieldUpsertDto dto)
    {
        if (!await db.Works.AnyAsync(w => w.Id == workId))
        {
            return NotFound();
        }

        if (await db.WorkKeyFields.AnyAsync(f => f.WorkId == workId && f.Name == dto.Name))
        {
            return Conflict(new { message = $"Параметр '{dto.Name}' уже существует в этом задании." });
        }

        var field = new WorkKeyField
        {
            WorkId = workId,
            Name = dto.Name,
            Description = dto.Description
        };

        db.WorkKeyFields.Add(field);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = field.Id }, ToDto(field));
    }

    [HttpGet("api/key-fields/{id:long}")]
    public async Task<ActionResult<WorkKeyFieldDto>> GetById(long id)
    {
        var field = await db.WorkKeyFields.FindAsync(id);
        if (field is null)
        {
            return NotFound();
        }

        return Ok(ToDto(field));
    }

    [HttpPut("api/key-fields/{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] WorkKeyFieldUpsertDto dto)
    {
        var field = await db.WorkKeyFields.FindAsync(id);
        if (field is null)
        {
            return NotFound();
        }

        if (await db.WorkKeyFields.AnyAsync(f => f.WorkId == field.WorkId && f.Name == dto.Name && f.Id != id))
        {
            return Conflict(new { message = $"Параметр '{dto.Name}' уже существует в этом задании." });
        }

        field.Name = dto.Name;
        field.Description = dto.Description;

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("api/key-fields/{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var field = await db.WorkKeyFields.FindAsync(id);
        if (field is null)
        {
            return NotFound();
        }

        db.WorkKeyFields.Remove(field);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static WorkKeyFieldDto ToDto(WorkKeyField f) =>
        new(f.Id, f.Name, f.Description);
}
