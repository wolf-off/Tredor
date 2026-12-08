using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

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
            return BadRequest(new { message = "У этого задания нет параметров." });
        }

        var students = await db.Enrollments
            .Where(e => e.SubjectId == work.SubjectId)
            .Include(e => e.Student)
            .Select(e => e.Student!)
            .ToListAsync();

        var rows = ImportUtil.ParseRows(dto.Text);
        if (rows.Count == 0)
        {
            return Ok(new ImportResultDto(0, new List<string> { "Нет данных для импорта." }));
        }

        var firstLower = rows[0].Select(t => t.ToLowerInvariant()).ToArray();
        var hasHeader = firstLower.Contains("email") || firstLower.Contains("full_name");

        var keyIndex = -1;
        var keyColumn = string.Empty;
        var paramColumns = new List<(int Column, WorkKeyField KeyField)>();
        var dataStart = 0;

        if (hasHeader)
        {
            keyIndex = Array.FindIndex(firstLower, t => t == "email" || t == "full_name");
            keyColumn = firstLower[keyIndex];
            dataStart = 1;

            for (var c = 0; c < firstLower.Length; c++)
            {
                if (c == keyIndex)
                {
                    continue;
                }

                var kf = keyFields.FirstOrDefault(f => string.Equals(f.Name, firstLower[c], StringComparison.OrdinalIgnoreCase));
                if (kf == null)
                {
                    return BadRequest(new { message = $"Неизвестная колонка параметра '{firstLower[c]}'." });
                }

                paramColumns.Add((c, kf));
            }
        }
        else
        {
            var classified = ImportUtil.ClassifyColumns(rows);

            for (var c = 0; c < classified.Length; c++)
            {
                if (classified[c] == "email" || classified[c] == "full_name")
                {
                    keyIndex = c;
                    break;
                }
            }

            if (keyIndex < 0)
            {
                return Ok(new ImportResultDto(0, new List<string> { "Не удалось определить колонку ученика (email или full_name)." }));
            }

            keyColumn = classified[keyIndex];

            var sortedKeyFields = keyFields.OrderBy(f => f.SortOrder).ThenBy(f => f.Name).ToList();
            var k = 0;
            for (var c = 0; c < classified.Length; c++)
            {
                if (c == keyIndex)
                {
                    continue;
                }

                if (k < sortedKeyFields.Count)
                {
                    paramColumns.Add((c, sortedKeyFields[k]));
                    k++;
                }
            }
        }

        var errors = new List<string>();
        var planned = new List<(Student Student, Dictionary<long, string> Values)>();

        for (var i = dataStart; i < rows.Count; i++)
        {
            var row = rows[i];
            var keyValue = keyIndex >= 0 && keyIndex < row.Length ? row[keyIndex].Trim() : string.Empty;

            if (keyValue.Length == 0)
            {
                errors.Add($"Строка {i + 1}: пустой {keyColumn}.");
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
                errors.Add($"Строка {i + 1}: ученик '{keyValue}' не найден.");
                continue;
            }

            if (matches.Count > 1)
            {
                errors.Add($"Строка {i + 1}: '{keyValue}' соответствует {matches.Count} ученикам.");
                continue;
            }

            var values = new Dictionary<long, string>();
            foreach (var (col, kf) in paramColumns)
            {
                if (col < row.Length && !string.IsNullOrWhiteSpace(row[col]))
                {
                    values[kf.Id] = row[col];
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
}
