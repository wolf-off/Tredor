using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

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
            return Conflict(new { message = $"Ученик '{DisplayName(student)}' уже зачислен на этот предмет." });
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

        var rows = ImportUtil.ParseRows(dto.Text);
        if (rows.Count == 0)
        {
            return Ok(new ImportResultDto(0, new List<string> { "Нет данных для импорта." }));
        }

        var knownFields = new HashSet<string> { "full_name", "email", "external_id" };
        var hasHeader = rows.Count >= 2 && rows[0].All(t => knownFields.Contains(t.ToLowerInvariant()));

        string[] fieldByColumn;
        var dataStart = 0;

        if (hasHeader)
        {
            fieldByColumn = rows[0].Select(t => t.ToLowerInvariant()).ToArray();
            dataStart = 1;
        }
        else
        {
            var classified = ImportUtil.ClassifyColumns(rows);
            fieldByColumn = new string[classified.Length];
            var externalAssigned = false;

            for (var c = 0; c < classified.Length; c++)
            {
                if (classified[c] == "email")
                {
                    fieldByColumn[c] = "email";
                }
                else if (classified[c] == "full_name")
                {
                    fieldByColumn[c] = "full_name";
                }
                else if (!externalAssigned)
                {
                    fieldByColumn[c] = "external_id";
                    externalAssigned = true;
                }
                else
                {
                    fieldByColumn[c] = string.Empty;
                }
            }
        }

        var imported = 0;
        var errors = new List<string>();

        for (var i = dataStart; i < rows.Count; i++)
        {
            var row = rows[i];
            string? fullName = null;
            string? email = null;
            string? externalId = null;

            for (var c = 0; c < fieldByColumn.Length && c < row.Length; c++)
            {
                var value = row[c];
                switch (fieldByColumn[c])
                {
                    case "full_name":
                        fullName = string.IsNullOrWhiteSpace(value) ? null : value;
                        break;
                    case "email":
                        email = string.IsNullOrWhiteSpace(value) ? null : value;
                        break;
                    case "external_id":
                        externalId = string.IsNullOrWhiteSpace(value) ? null : value;
                        break;
                }
            }

            var student = await GetOrCreateStudentAsync(fullName, email, externalId);

            if (await db.Enrollments.AnyAsync(e => e.SubjectId == subjectId && e.StudentId == student.Id))
            {
                errors.Add($"'{DisplayName(student)}' уже зачислен");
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
}
