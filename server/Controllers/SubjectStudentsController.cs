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

        var student = await GetOrCreateStudentAsync(dto.FullName, dto.Email, dto.ExternalId);

        if (await db.Enrollments.AnyAsync(e => e.SubjectId == subjectId && e.StudentId == student.Id))
        {
            return Conflict(new { message = $"Student '{DisplayName(student)}' is already enrolled in this subject." });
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

    [HttpPost("import")]
    public async Task<ActionResult<ImportResultDto>> Import(long subjectId, [FromBody] ImportStudentsDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var rows = ParseTsv(dto.Text);
        var imported = 0;
        var errors = new List<string>();

        foreach (var row in rows)
        {
            var student = await GetOrCreateStudentAsync(
                Get(row, "full_name"),
                Get(row, "email"),
                Get(row, "external_id"));

            if (await db.Enrollments.AnyAsync(e => e.SubjectId == subjectId && e.StudentId == student.Id))
            {
                errors.Add($"'{DisplayName(student)}' already enrolled");
                continue;
            }

            db.Enrollments.Add(new Enrollment
            {
                SubjectId = subjectId,
                StudentId = student.Id,
                EnrolledAt = DateOnly.FromDateTime(DateTime.UtcNow)
            });
            imported++;
        }

        await db.SaveChangesAsync();

        return Ok(new ImportResultDto(imported, errors));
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

    private async Task<Student> GetOrCreateStudentAsync(string? fullName, string? email, string? externalId)
    {
        if (email != null)
        {
            var existing = await db.Students.FirstOrDefaultAsync(s => s.Email == email);
            if (existing != null)
            {
                return existing;
            }
        }

        var student = new Student
        {
            FullName = fullName,
            Email = email,
            ExternalId = externalId
        };

        db.Students.Add(student);
        await db.SaveChangesAsync();

        return student;
    }

    private static string DisplayName(Student s) =>
        s.FullName ?? s.Email ?? $"#{s.Id}";

    private static string? Get(Dictionary<string, string> row, string key) =>
        row.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

    private static List<Dictionary<string, string>> ParseTsv(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');

        var headerIndex = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(lines[i]))
            {
                headerIndex = i;
                break;
            }
        }

        if (headerIndex < 0)
        {
            return new List<Dictionary<string, string>>();
        }

        var headers = lines[headerIndex].Split('\t').Select(h => h.Trim().ToLowerInvariant()).ToArray();
        var result = new List<Dictionary<string, string>>();

        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var values = lines[i].Split('\t');
            var row = new Dictionary<string, string>();
            for (var j = 0; j < headers.Length && j < values.Length; j++)
            {
                row[headers[j]] = values[j];
            }
            result.Add(row);
        }

        return result;
    }
}
