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

        var email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();
        if (email != null && await db.Students.AnyAsync(s => s.Email == email && s.Id != id))
        {
            return Conflict(new { message = $"Student with email '{email}' already exists." });
        }

        student.FullName = string.IsNullOrWhiteSpace(dto.FullName) ? null : dto.FullName.Trim();
        student.Email = email;
        student.ExternalId = string.IsNullOrWhiteSpace(dto.ExternalId) ? null : dto.ExternalId.Trim();

        await db.SaveChangesAsync();

        return NoContent();
    }

    private static StudentDto ToDto(Student s) =>
        new(s.Id, s.FullName, s.Email, s.ExternalId, s.CreatedAt);
}
