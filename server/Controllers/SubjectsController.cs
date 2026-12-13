using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/subjects")]
public class SubjectsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubjectDto>>> GetAll()
    {
        var subjects = await db.Subjects
            .OrderBy(s => s.Name)
            .Select(s => ToDto(s))
            .ToListAsync();

        return Ok(subjects);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SubjectDto>> GetById(long id)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        return Ok(ToDto(subject));
    }

    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create([FromBody] SubjectUpsertDto dto)
    {
        var subject = new Subject
        {
            Name = dto.Name,
            Folder = dto.Folder,
            Sync = dto.Sync,
            Description = dto.Description
        };

        db.Subjects.Add(subject);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = subject.Id }, ToDto(subject));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] SubjectUpsertDto dto)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        subject.Name = dto.Name;
        subject.Folder = dto.Folder;
        subject.Sync = dto.Sync;
        subject.Description = dto.Description;

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var subject = await db.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        db.Subjects.Remove(subject);
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static SubjectDto ToDto(Subject s) =>
        new(s.Id, s.Name, s.Folder, s.Sync, s.Description, s.CreatedAt);
}
