using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
public class WorkKeyFieldsController(AppDbContext db) : ControllerBase
{
    [HttpGet("api/works/{workId:long}/key-fields")]
    public async Task<ActionResult<IEnumerable<WorkKeyFieldDto>>> GetByWork(long workId)
    {
        if (!await db.Works.AnyAsync(w => w.Id == workId))
        {
            return NotFound();
        }

        var fields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .Select(f => ToDto(f))
            .ToListAsync();

        return Ok(fields);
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
            return Conflict(new { message = $"Parameter '{dto.Name}' already exists in this work." });
        }

        var field = new WorkKeyField
        {
            WorkId = workId,
            Name = dto.Name,
            Description = dto.Description,
            SortOrder = dto.SortOrder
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
            return Conflict(new { message = $"Parameter '{dto.Name}' already exists in this work." });
        }

        field.Name = dto.Name;
        field.Description = dto.Description;
        field.SortOrder = dto.SortOrder;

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
        new(f.Id, f.Name, f.Description, f.SortOrder);
}
