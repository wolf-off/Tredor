using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/subjects/{subjectId:long}/attendance")]
public class AttendanceController(
    AppDbContext db,
    IWebHostEnvironment env,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<AttendanceController> logger) : ControllerBase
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
            .Select(d => new AttendanceDayDto(d.Id, d.Day, d.PhotoPath != null))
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

        return CreatedAtAction(nameof(GetTable), new { subjectId }, new AttendanceDayDto(attendanceDay.Id, day, false));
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

        string? photoPath = null;
        if (!string.IsNullOrWhiteSpace(dto.PhotoBase64))
        {
            try
            {
                photoPath = await SavePhotoAsync(subjectId, day, dto.PhotoBase64);
            }
            catch (InvalidDataException ex)
            {
                return Ok(new AttendanceImportResultDto(0, day, 0, 0, new List<string> { ex.Message }));
            }
            catch (Exception)
            {
                return Ok(new AttendanceImportResultDto(0, day, 0, 0, new List<string> { "Не удалось сохранить фото." }));
            }
        }

        var attendanceDay = new AttendanceDay
        {
            SubjectId = subjectId,
            Day = day,
            PhotoPath = photoPath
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

    [HttpPost("recognize")]
    public async Task<ActionResult<AttendanceRecognizeResultDto>> Recognize(long subjectId, [FromBody] RecognizeAttendanceDto dto)
    {
        if (!await db.Subjects.AnyAsync(s => s.Id == subjectId))
        {
            return NotFound();
        }

        var apiKey = configuration["YandexWorkflow:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Problem("YandexWorkflow:ApiKey не задан — распознавание невозможно.", statusCode: 500);
        }

        var startUrl = configuration["YandexWorkflow:StartUrl"]
            ?? "https://serverless-workflows.api.cloud.yandex.net/workflows/v1/execution/dfqpj4276c8e7m0skdnm/start";

        var executionUrl = configuration["YandexWorkflow:ExecutionUrl"]
            ?? "https://serverless-workflows.api.cloud.yandex.net/workflows/v1/execution/";

        var students = await db.Enrollments
            .Where(e => e.SubjectId == subjectId)
            .Include(e => e.Student)
            .OrderBy(e => e.Student!.FullName)
            .ToListAsync();

        var list = string.Join("\n", students.Select(e =>
            e.Student!.FullName ?? e.Student.Email ?? $"#{e.StudentId}"));

        try
        {
            var lines = await RunWorkflowAsync(startUrl, executionUrl, apiKey, dto.PhotoBase64, list);
            return Ok(new AttendanceRecognizeResultDto(lines));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка распознавания фото через Yandex workflow");
            return Problem(ex.Message, statusCode: 502);
        }
    }

    [HttpGet("days/{dayId:long}/photo")]
    public async Task<IActionResult> GetPhoto(long subjectId, long dayId)
    {
        var day = await db.AttendanceDays
            .FirstOrDefaultAsync(d => d.Id == dayId && d.SubjectId == subjectId);

        if (day is null || string.IsNullOrEmpty(day.PhotoPath))
        {
            return NotFound();
        }

        var relative = day.PhotoPath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(AttendanceBaseDir(), relative));

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        return PhysicalFile(fullPath, "image/jpeg");
    }

    private async Task<List<string>> RunWorkflowAsync(string startUrl, string executionUrlPrefix, string apiKey, string photoBase64, string list)
    {
        var imgBase64 = NormalizeBase64(photoBase64);

        logger.LogInformation(
            "Yandex workflow: отправка запроса {Method} {Url}; img_base64 (len={Len}, content=...); list={List}",
            HttpMethod.Post.Method,
            startUrl,
            imgBase64.Length,
            list);

        var executionId = await StartExecutionAsync(startUrl, apiKey, imgBase64, list);

        var deadline = DateTime.UtcNow.AddSeconds(120);
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(3000);

            var executionJson = await GetExecutionAsync(executionUrlPrefix + executionId, apiKey);

            logger.LogInformation(
                "Yandex workflow: состояние {ExecutionId}: {Status}; raw={Raw}",
                executionId,
                GetStatus(executionJson),
                RedactImgBase64(executionJson));

            if (IsTerminal(executionJson, out var failed))
            {
                if (failed)
                {
                    throw new InvalidOperationException($"Workflow завершился с ошибкой: {RedactImgBase64(executionJson)}");
                }

                logger.LogInformation(
                    "Yandex workflow: получен результат (до обработки) {ExecutionId}: {Body}",
                    executionId,
                    RedactImgBase64(executionJson));

                return ExtractLines(executionJson);
            }
        }

        throw new TimeoutException("Workflow не завершился за отведённое время.");
    }

    private async Task<string> StartExecutionAsync(string startUrl, string apiKey, string imgBase64, string list)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, startUrl);
        request.Headers.TryAddWithoutValidation("Authorization", $"Api-Key {apiKey}");
        request.Content = JsonContent.Create(new
        {
            img_base64 = imgBase64,
            list = list
        });

        using var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(60);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        logger.LogInformation(
            "Yandex workflow: ответ на старт (до обработки) {StatusCode}: {Body}",
            response.StatusCode,
            RedactImgBase64(body));

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Workflow старт вернул {response.StatusCode}: {RedactImgBase64(body)}");
        }

        var id = GetExecutionId(body);
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidOperationException($"Workflow не вернул executionId: {body}");
        }

        return id;
    }

    private async Task<string> GetExecutionAsync(string url, string apiKey)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Authorization", $"Api-Key {apiKey}");

        using var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(60);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Workflow статус вернул {response.StatusCode}: {RedactImgBase64(body)}");
        }

        return body;
    }

    private static string? GetExecutionId(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object
                && doc.RootElement.TryGetProperty("executionId", out var id)
                && id.ValueKind == JsonValueKind.String)
            {
                return id.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static string GetStatus(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return FindStatus(doc.RootElement);
        }
        catch (JsonException)
        {
        }

        return "UNKNOWN";
    }

    private static string FindStatus(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Name.Equals("status", StringComparison.OrdinalIgnoreCase)
                    || prop.Name.Equals("executionStatus", StringComparison.OrdinalIgnoreCase)
                    || prop.Name.Equals("state", StringComparison.OrdinalIgnoreCase))
                {
                    return prop.Value.ValueKind == JsonValueKind.String
                        ? prop.Value.GetString() ?? "UNKNOWN"
                        : prop.Value.ToString();
                }
            }

            foreach (var prop in el.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Object || prop.Value.ValueKind == JsonValueKind.Array)
                {
                    var nested = FindStatus(prop.Value);
                    if (nested != "UNKNOWN")
                    {
                        return nested;
                    }
                }
            }
        }

        return "UNKNOWN";
    }

    private static bool IsTerminal(string raw, out bool failed)
    {
        var s = GetStatus(raw).ToUpperInvariant();

        if (s.Contains("COMPLETED") || s.Contains("SUCCEEDED") || s.Contains("DONE") || s.Contains("SUCCESS") || s.Contains("FINISHED"))
        {
            failed = false;
            return true;
        }

        if (s.Contains("FAIL") || s.Contains("ERROR") || s.Contains("CANCEL") || s.Contains("TERMINATED"))
        {
            failed = true;
            return true;
        }

        // Fallback: if status is missing/unknown, a completed execution exposes result/output,
        // a failed one exposes error.
        if (HasField(raw, "result") || HasField(raw, "output") || HasField(raw, "response"))
        {
            failed = false;
            return true;
        }

        if (HasField(raw, "error"))
        {
            failed = true;
            return true;
        }

        failed = false;
        return false;
    }

    private static bool HasField(string raw, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return HasNonEmpty(doc.RootElement, name);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool HasNonEmpty(JsonElement el, string name)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            if (el.TryGetProperty(name, out var prop)
                && prop.ValueKind != JsonValueKind.Null
                && prop.ValueKind != JsonValueKind.Undefined)
            {
                if (prop.ValueKind != JsonValueKind.String || !string.IsNullOrEmpty(prop.GetString()))
                {
                    return true;
                }
            }

            foreach (var p in el.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.Object || p.Value.ValueKind == JsonValueKind.Array)
                {
                    if (HasNonEmpty(p.Value, name))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static List<string> ExtractLines(string raw)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(raw);
        }
        catch (JsonException)
        {
            return new List<string>();
        }

        return CollectLines(node);
    }

    private static List<string> CollectLines(JsonNode? node)
    {
        var lines = new List<string>();

        if (node is JsonValue value)
        {
            if (value.TryGetValue<string>(out var inner) && LooksLikeJson(inner))
            {
                try
                {
                    return CollectLines(JsonNode.Parse(inner));
                }
                catch (JsonException)
                {
                    return lines;
                }
            }

            return lines;
        }

        if (node is JsonObject obj)
        {
            if (obj["lines"] is JsonArray direct)
            {
                foreach (var item in direct)
                {
                    lines.Add(CleanName(item?.ToString() ?? string.Empty));
                }

                return lines;
            }

            if (obj["resultJson"] is JsonValue resultJson
                && resultJson.TryGetValue<string>(out var resultJsonText)
                && LooksLikeJson(resultJsonText))
            {
                try
                {
                    var found = CollectLines(JsonNode.Parse(resultJsonText));
                    if (found.Count > 0)
                    {
                        return found;
                    }
                }
                catch (JsonException)
                {
                }
            }

            foreach (var prop in obj)
            {
                var found = CollectLines(prop.Value);
                if (found.Count > 0)
                {
                    return found;
                }
            }
        }
        else if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                var found = CollectLines(item);
                if (found.Count > 0)
                {
                    return found;
                }
            }
        }

        return lines;
    }

    private static bool LooksLikeJson(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var first = text[0];
        return first == '{' || first == '[' || first == '"';
    }

    private static string CleanName(string name)
    {
        return name.Trim().Trim('*').Trim();
    }

    private static string NormalizeBase64(string value)
    {
        var comma = value.IndexOf(',');
        return comma >= 0 ? value[(comma + 1)..] : value;
    }

    // Replaces any img_base64 value (including escaped JSON forms) with "..." for safe logging.
    private static string RedactImgBase64(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return raw ?? string.Empty;
        }

        try
        {
            var node = JsonNode.Parse(raw);
            var redacted = RedactNode(node);
            return redacted?.ToJsonString() ?? raw;
        }
        catch (JsonException)
        {
            return Regex.Replace(
                raw,
                "\"?img_base64\"?\\s*:\\s*\"(?:\\\\.|[^\"\\\\])*\"",
                "\"img_base64\": \"...\"",
                RegexOptions.IgnoreCase);
        }
    }

    private static JsonNode? RedactNode(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
            {
                var copy = new JsonObject();
                foreach (var prop in obj)
                {
                    copy[prop.Key] = prop.Key.Equals("img_base64", StringComparison.OrdinalIgnoreCase)
                        ? "..."
                        : RedactNode(prop.Value);
                }

                return copy;
            }
            case JsonArray arr:
            {
                var copy = new JsonArray();
                foreach (var item in arr)
                {
                    copy.Add(RedactNode(item));
                }

                return copy;
            }
            case JsonValue value:
            {
                if (value.TryGetValue<string>(out var inner) && LooksLikeJson(inner))
                {
                    try
                    {
                        var innerNode = JsonNode.Parse(inner);
                        return JsonValue.Create(RedactNode(innerNode)?.ToJsonString() ?? inner);
                    }
                    catch (JsonException)
                    {
                    }
                }

                return value.DeepClone();
            }
            default:
                return node?.DeepClone();
        }
    }

    private async Task<string?> SavePhotoAsync(long subjectId, DateOnly day, string? photoBase64)
    {
        if (string.IsNullOrWhiteSpace(photoBase64))
        {
            return null;
        }

        var base64 = NormalizeBase64(photoBase64);

        byte[] data;
        try
        {
            data = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            throw new InvalidDataException("Фото должно быть в формате JPEG (некорректные данные).");
        }

        if (data.Length < 2 || data[0] != 0xFF || data[1] != 0xD8)
        {
            throw new InvalidDataException("Фото должно быть в формате JPEG.");
        }

        var subject = await db.Subjects.FindAsync(subjectId);
        var code = SafeCode(subject?.Folder, subjectId);

        var dir = Path.Combine(AttendanceBaseDir(), code);
        Directory.CreateDirectory(dir);

        var fileName = $"{day:yyyy-MM-dd}.jpeg";
        await System.IO.File.WriteAllBytesAsync(Path.Combine(dir, fileName), data);

        return $"{code}/{fileName}";
    }

    private string AttendanceBaseDir() =>
        Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "Data", "Attendance"));

    private static string SafeCode(string? code, long subjectId)
    {
        var value = string.IsNullOrWhiteSpace(code) ? subjectId.ToString() : code.Trim();
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '_');
        }

        return value;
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
