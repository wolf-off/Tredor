using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/works/{workId:long}")]
public class WorkKeyFieldValuesController(AppDbContext db) : ControllerBase
{
    [HttpGet("key-field-values")]
    public async Task<ActionResult<KeyFieldValueMatrixDto>> GetMatrix(long workId)
    {
        var work = await db.Works.FindAsync(workId);
        if (work is null)
        {
            return NotFound();
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Name)
            .ToListAsync();

        var enrolled = await db.Enrollments
            .Where(e => e.SubjectId == work.SubjectId)
            .Include(e => e.Student)
            .OrderBy(e => e.Student!.FullName)
            .ToListAsync();

        var values = await db.WorkKeyFieldValues
            .Where(v => v.WorkId == workId)
            .ToListAsync();

        var valueMap = values
            .GroupBy(v => v.StudentId)
            .ToDictionary(g => g.Key, g => g.ToDictionary(v => v.KeyFieldId, v => v.Value));

        var students = enrolled.Select(e => new MatrixStudentDto(
            e.StudentId,
            e.Student!.FullName,
            e.Student.Email,
            keyFields.Select(kf => new MatrixValueDto(
                kf.Id,
                valueMap.TryGetValue(e.StudentId, out var m) && m.TryGetValue(kf.Id, out var val) ? val : null)).ToList()
        )).ToList();

        return Ok(new KeyFieldValueMatrixDto(
            workId,
            keyFields.Select(kf => kf.Id).ToList(),
            keyFields.Select(kf => kf.Name).ToList(),
            students));
    }

    [HttpGet("students/{studentId:long}/key-field-values")]
    public async Task<ActionResult<StudentKeyFieldValuesDto>> GetForStudent(long workId, long studentId)
    {
        var work = await db.Works.FindAsync(workId);
        if (work is null)
        {
            return NotFound();
        }

        var student = await db.Students.FindAsync(studentId);
        if (student is null)
        {
            return NotFound();
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Name)
            .ToListAsync();

        var values = await db.WorkKeyFieldValues
            .Where(v => v.WorkId == workId && v.StudentId == studentId)
            .ToListAsync();

        var valueByKeyField = values.ToDictionary(v => v.KeyFieldId, v => v.Value);

        return Ok(new StudentKeyFieldValuesDto(
            student.Id,
            student.FullName,
            student.Email,
            keyFields.Select(kf => new KeyFieldValueDto(
                kf.Id,
                kf.Name,
                valueByKeyField.TryGetValue(kf.Id, out var val) ? val : null)).ToList()));
    }

    [HttpPut("students/{studentId:long}/key-field-values")]
    public async Task<IActionResult> SaveForStudent(long workId, long studentId, [FromBody] List<KeyFieldValueInputDto> inputs)
    {
        var work = await db.Works.FindAsync(workId);
        if (work is null)
        {
            return NotFound();
        }

        var student = await db.Students.FindAsync(studentId);
        if (student is null)
        {
            return NotFound();
        }

        var keyFieldIds = inputs.Select(i => i.KeyFieldId).ToList();
        var validKeyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId && keyFieldIds.Contains(f.Id))
            .Select(f => f.Id)
            .ToListAsync();

        var existing = await db.WorkKeyFieldValues
            .Where(v => v.WorkId == workId && v.StudentId == studentId)
            .ToListAsync();

        foreach (var input in inputs)
        {
            if (!validKeyFields.Contains(input.KeyFieldId))
            {
                continue;
            }

            var value = string.IsNullOrWhiteSpace(input.Value) ? null : input.Value.Trim();
            var current = existing.FirstOrDefault(v => v.KeyFieldId == input.KeyFieldId);

            if (value == null)
            {
                if (current != null)
                {
                    db.WorkKeyFieldValues.Remove(current);
                }
            }
            else if (current != null)
            {
                current.Value = value;
            }
            else
            {
                db.WorkKeyFieldValues.Add(new WorkKeyFieldValue
                {
                    WorkId = workId,
                    StudentId = studentId,
                    KeyFieldId = input.KeyFieldId,
                    Value = value
                });
            }
        }

        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("key-field-values/import")]
    public async Task<ActionResult<ImportResultDto>> Import(long workId, [FromBody] ImportTextDto dto)
    {
        var work = await db.Works.FindAsync(workId);
        if (work is null)
        {
            return NotFound();
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .ToListAsync();

        if (keyFields.Count == 0)
        {
            return BadRequest(new { message = "This work has no parameters." });
        }

        var students = await db.Enrollments
            .Where(e => e.SubjectId == work.SubjectId)
            .Include(e => e.Student)
            .Select(e => e.Student!)
            .ToListAsync();

        var (headers, rows) = ParseTsv(dto.Text);

        string? keyColumn = null;
        foreach (var h in headers)
        {
            if (h == "email" || h == "full_name")
            {
                keyColumn = h;
                break;
            }
        }

        if (keyColumn == null)
        {
            return BadRequest(new { message = "Header must contain an 'email' or 'full_name' column." });
        }

        var paramColumns = headers.Where(h => h != keyColumn).ToList();
        var keyFieldByColumn = new Dictionary<string, WorkKeyField>();
        foreach (var col in paramColumns)
        {
            var kf = keyFields.FirstOrDefault(f => string.Equals(f.Name, col, StringComparison.OrdinalIgnoreCase));
            if (kf == null)
            {
                return BadRequest(new { message = $"Unknown parameter column '{col}'." });
            }
            keyFieldByColumn[col] = kf;
        }

        var errors = new List<string>();
        var planned = new List<(Student Student, Dictionary<long, string> Values)>();

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var keyValue = row.TryGetValue(keyColumn, out var kv) ? kv.Trim() : string.Empty;
            if (keyValue.Length == 0)
            {
                errors.Add($"Row {i + 1}: empty {keyColumn}.");
                continue;
            }

            List<Student> matches;
            if (keyColumn == "email")
            {
                matches = students.Where(s => string.Equals(s.Email, keyValue, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            else
            {
                var tokens = Tokenize(keyValue);
                matches = students.Where(s => NameMatches(s.FullName, tokens)).ToList();
            }

            if (matches.Count == 0)
            {
                errors.Add($"Row {i + 1}: no student found for '{keyValue}'.");
                continue;
            }

            if (matches.Count > 1)
            {
                errors.Add($"Row {i + 1}: '{keyValue}' matches {matches.Count} students.");
                continue;
            }

            var values = new Dictionary<long, string>();
            foreach (var col in paramColumns)
            {
                var kf = keyFieldByColumn[col];
                if (row.TryGetValue(col, out var raw) && !string.IsNullOrWhiteSpace(raw))
                {
                    values[kf.Id] = raw.Trim();
                }
            }
            planned.Add((matches[0], values));
        }

        if (errors.Count > 0)
        {
            return Ok(new ImportResultDto(0, errors));
        }

        var imported = 0;
        foreach (var (student, values) in planned)
        {
            var existing = await db.WorkKeyFieldValues
                .Where(v => v.WorkId == workId && v.StudentId == student.Id)
                .ToListAsync();

            foreach (var (keyFieldId, value) in values)
            {
                var current = existing.FirstOrDefault(v => v.KeyFieldId == keyFieldId);
                if (current != null)
                {
                    current.Value = value;
                }
                else
                {
                    db.WorkKeyFieldValues.Add(new WorkKeyFieldValue
                    {
                        WorkId = workId,
                        StudentId = student.Id,
                        KeyFieldId = keyFieldId,
                        Value = value
                    });
                }
                imported++;
            }
        }

        await db.SaveChangesAsync();

        return Ok(new ImportResultDto(imported, errors));
    }

    private static string[] Tokenize(string? name) =>
        (name ?? string.Empty).ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

    private static bool NameMatches(string? studentFullName, string[] importTokens)
    {
        if (importTokens.Length == 0)
        {
            return false;
        }

        var remaining = new List<string>(Tokenize(studentFullName));
        foreach (var t in importTokens)
        {
            var idx = remaining.IndexOf(t);
            if (idx < 0)
            {
                return false;
            }
            remaining.RemoveAt(idx);
        }

        return true;
    }

    private static (string[] Headers, List<Dictionary<string, string>> Rows) ParseTsv(string text)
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
            return (Array.Empty<string>(), new List<Dictionary<string, string>>());
        }

        var headers = lines[headerIndex].Split('\t').Select(h => h.Trim().ToLowerInvariant()).ToArray();
        var rows = new List<Dictionary<string, string>>();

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
            rows.Add(row);
        }

        return (headers, rows);
    }
}
