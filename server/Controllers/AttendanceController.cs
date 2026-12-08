using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/subjects/{subjectId:long}/attendance")]
public class AttendanceController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AttendanceTableDto>> GetTable(long subjectId)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var days = await db.AttendanceDays
            .Where(d => d.SubjectId == subjectId)
            .OrderBy(d => d.Day)
            .Select(d => new AttendanceDayDto(d.Id, d.Day))
            .ToListAsync();

        var students = await db.Enrollments
            .Where(e => e.SubjectId == subjectId)
            .Include(e => e.Student)
            .OrderBy(e => e.Student!.FullName)
            .Select(e => new AttendanceStudentDto(e.StudentId, e.Student!.FullName, e.Student.Email))
            .ToListAsync();

        var dayIds = days.Select(d => d.Id).ToList();
        var studentIds = students.Select(s => s.StudentId).ToList();

        var records = new List<AttendanceRecordDto>();
        if (dayIds.Count > 0 && studentIds.Count > 0)
        {
            records = await db.AttendanceRecords
                .Where(r => dayIds.Contains(r.DayId) && studentIds.Contains(r.StudentId))
                .Select(r => new AttendanceRecordDto(r.DayId, r.StudentId, r.Present))
                .ToListAsync();
        }

        return Ok(new AttendanceTableDto(days, students, records));
    }

    [HttpPost("days")]
    public async Task<ActionResult<AttendanceDayDto>> AddDay(long subjectId, [FromBody] SaveAttendanceDayDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var day = dto.Day ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (await db.AttendanceDays.AnyAsync(d => d.SubjectId == subjectId && d.Day == day))
        {
            return Conflict(new { message = $"День '{day:yyyy-MM-dd}' уже зарегистрирован." });
        }

        var attendanceDay = new AttendanceDay
        {
            SubjectId = subjectId,
            Day = day
        };

        db.AttendanceDays.Add(attendanceDay);
        await db.SaveChangesAsync();

        await SaveRecordsAsync(subjectId, attendanceDay.Id, dto.Records);

        return CreatedAtAction(nameof(GetTable), new { subjectId }, new AttendanceDayDto(attendanceDay.Id, day));
    }

    [HttpPut("days/{dayId:long}")]
    public async Task<IActionResult> UpdateDay(long subjectId, long dayId, [FromBody] SaveAttendanceDayDto dto)
    {
        var attendanceDay = await db.AttendanceDays
            .FirstOrDefaultAsync(d => d.Id == dayId && d.SubjectId == subjectId);

        if (attendanceDay is null)
        {
            return NotFound();
        }

        var day = dto.Day ?? attendanceDay.Day;
        if (await db.AttendanceDays.AnyAsync(d => d.SubjectId == subjectId && d.Day == day && d.Id != dayId))
        {
            return Conflict(new { message = $"День '{day:yyyy-MM-dd}' уже зарегистрирован." });
        }

        attendanceDay.Day = day;

        var existing = await db.AttendanceRecords
            .Where(r => r.DayId == dayId)
            .ToListAsync();
        db.AttendanceRecords.RemoveRange(existing);

        await db.SaveChangesAsync();

        await SaveRecordsAsync(subjectId, dayId, dto.Records);

        return NoContent();
    }

    [HttpDelete("days/{dayId:long}")]
    public async Task<IActionResult> DeleteDay(long subjectId, long dayId)
    {
        var attendanceDay = await db.AttendanceDays
            .FirstOrDefaultAsync(d => d.Id == dayId && d.SubjectId == subjectId);

        if (attendanceDay is null)
        {
            return NotFound();
        }

        db.AttendanceDays.Remove(attendanceDay);
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("days/{dayId:long}/records/{studentId:long}")]
    public async Task<IActionResult> SetRecord(long subjectId, long dayId, long studentId, [FromBody] SetAttendanceRecordDto dto)
    {
        var dayExists = await db.AttendanceDays.AnyAsync(d => d.Id == dayId && d.SubjectId == subjectId);
        if (!dayExists)
        {
            return NotFound();
        }

        var enrolled = await db.Enrollments.AnyAsync(e => e.SubjectId == subjectId && e.StudentId == studentId);
        if (!enrolled)
        {
            return NotFound();
        }

        var record = await db.AttendanceRecords
            .FirstOrDefaultAsync(r => r.DayId == dayId && r.StudentId == studentId);

        if (record is null)
        {
            record = new AttendanceRecord
            {
                DayId = dayId,
                StudentId = studentId,
                Present = dto.Present
            };
            db.AttendanceRecords.Add(record);
        }
        else
        {
            record.Present = dto.Present;
        }

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("import")]
    public async Task<ActionResult<AttendanceImportResultDto>> Import(long subjectId, [FromBody] ImportAttendanceDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var lines = dto.Text.Replace("\r\n", "\n").Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        if (lines.Count == 0)
        {
            return Ok(new AttendanceImportResultDto(0, default, 0, 0, new List<string> { "Нет данных для импорта." }));
        }

        var day = dto.Day ?? DateOnly.FromDateTime(DateTime.UtcNow);

        if (await db.AttendanceDays.AnyAsync(d => d.SubjectId == subjectId && d.Day == day))
        {
            return Ok(new AttendanceImportResultDto(
                0, day, 0, 0,
                new List<string> { $"День '{day:yyyy-MM-dd}' уже зарегистрирован." }));
        }

        var students = await db.Enrollments
            .Where(e => e.SubjectId == subjectId)
            .Include(e => e.Student)
            .ToListAsync();

        var nameLines = lines;
        var errors = new List<string>();
        var presentIds = new HashSet<long>();

        foreach (var line in nameLines)
        {
            var tokens = ImportUtil.NameTokens(line);
            if (tokens.Length == 0)
            {
                errors.Add($"Не удалось определить имя: '{line}'");
                continue;
            }

            var matches = students
                .Where(s => ImportUtil.NameMatches(tokens, ImportUtil.NameTokens(s.Student!.FullName)))
                .ToList();

            if (matches.Count == 0)
            {
                errors.Add($"Студент не найден: '{line}'");
            }
            else if (matches.Count > 1)
            {
                errors.Add($"Неоднозначно: '{line}' подходит нескольким студентам");
            }
            else
            {
                presentIds.Add(matches[0].StudentId);
            }
        }

        if (errors.Count > 0)
        {
            return Ok(new AttendanceImportResultDto(0, day, 0, 0, errors));
        }

        var attendanceDay = new AttendanceDay
        {
            SubjectId = subjectId,
            Day = day
        };
        db.AttendanceDays.Add(attendanceDay);
        await db.SaveChangesAsync();

        foreach (var enrollment in students)
        {
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                DayId = attendanceDay.Id,
                StudentId = enrollment.StudentId,
                Present = presentIds.Contains(enrollment.StudentId)
            });
        }

        await db.SaveChangesAsync();

        return Ok(new AttendanceImportResultDto(
            attendanceDay.Id,
            day,
            presentIds.Count,
            students.Count - presentIds.Count,
            new List<string>()));
    }

    private async Task SaveRecordsAsync(long subjectId, long dayId, List<AttendanceRecordInputDto> records)
    {
        var enrolledIds = await db.Enrollments
            .Where(e => e.SubjectId == subjectId)
            .Select(e => e.StudentId)
            .ToListAsync();

        var presentByStudent = new Dictionary<long, bool>();
        foreach (var r in records)
        {
            presentByStudent[r.StudentId] = r.Present;
        }

        foreach (var studentId in enrolledIds)
        {
            var present = presentByStudent.TryGetValue(studentId, out var value) && value;
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                DayId = dayId,
                StudentId = studentId,
                Present = present
            });
        }

        await db.SaveChangesAsync();
    }
}
