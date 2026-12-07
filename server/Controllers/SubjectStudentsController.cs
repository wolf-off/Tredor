using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/subjects/{subjectId:long}/students")]
public class SubjectStudentsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SubjectStudentDto>>> GetStudents(long subjectId)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var students = await db.Enrollments
            .Where(e => e.SubjectId == subjectId)
            .Include(e => e.Student)
            .OrderBy(e => e.Student!.FullName)
            .Select(e => new SubjectStudentDto(
                e.Id,
                e.StudentId,
                e.Student!.FullName,
                e.Student.Email,
                e.Student.ExternalId,
                e.EnrolledAt))
            .ToListAsync();

        return Ok(students);
    }

    [HttpPost]
    public async Task<ActionResult<SubjectStudentDto>> Enroll(long subjectId, [FromBody] EnrollStudentDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var email = dto.Email.Trim();
        var student = await db.Students.FirstOrDefaultAsync(s => s.Email == email);

        if (student is null)
        {
            student = new Student
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                ExternalId = dto.ExternalId?.Trim()
            };
            db.Students.Add(student);
            await db.SaveChangesAsync();
        }

        if (await db.Enrollments.AnyAsync(e => e.SubjectId == subjectId && e.StudentId == student.Id))
        {
            return Conflict(new { message = $"Student '{student.FullName}' is already enrolled in this subject." });
        }

        var enrollment = new Enrollment
        {
            SubjectId = subjectId,
            StudentId = student.Id,
            EnrolledAt = dto.EnrolledAt ?? DateOnly.FromDateTime(DateTime.UtcNow)
        };

        db.Enrollments.Add(enrollment);
        await db.SaveChangesAsync();

        var result = new SubjectStudentDto(
            enrollment.Id,
            student.Id,
            student.FullName,
            student.Email,
            student.ExternalId,
            enrollment.EnrolledAt);

        return CreatedAtAction(nameof(GetStudents), new { subjectId }, result);
    }

    [HttpDelete("{studentId:long}")]
    public async Task<IActionResult> Unenroll(long subjectId, long studentId)
    {
        var enrollment = await db.Enrollments
            .FirstOrDefaultAsync(e => e.SubjectId == subjectId && e.StudentId == studentId);

        if (enrollment is null)
        {
            return NotFound();
        }

        db.Enrollments.Remove(enrollment);
        await db.SaveChangesAsync();

        return NoContent();
    }
}
