using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController(AppDbContext db) : ControllerBase
{
    [HttpGet("{id:long}")]
    public async Task<ActionResult<StudentDto>> GetById(long id)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        return Ok(ToDto(student));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] StudentUpsertDto dto)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        var email = dto.Email.Trim();
        if (await db.Students.AnyAsync(s => s.Email == email && s.Id != id))
        {
            return Conflict(new { message = $"Student with email '{email}' already exists." });
        }

        student.FullName = dto.FullName.Trim();
        student.Email = email;
        student.ExternalId = dto.ExternalId?.Trim();

        await db.SaveChangesAsync();

        return NoContent();
    }

    private static StudentDto ToDto(Student s) =>
        new(s.Id, s.FullName, s.Email, s.ExternalId, s.CreatedAt);
}
