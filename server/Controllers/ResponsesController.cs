using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api")]
public class ResponsesController(
    AppDbContext db,
    IWebHostEnvironment env,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<ResponsesController> logger) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<IEnumerable<PendingSubjectGroupDto>>> Dashboard()
    {
        var pending = await db.Responses
            .Include(r => r.Student)
            .Include(r => r.Work).ThenInclude(w => w!.Subject)
            .Where(r => r.SendStatus != SendStatus.sent
                || r.ParseError != null
                || r.FormationError != null
                || r.SendingError != null)
            .OrderBy(r => r.ReceivedAt)
            .ToListAsync();

        var ids = pending.Select(r => r.Id).ToList();

        var previews = await db.ResponseArtifacts
            .Where(a => ids.Contains(a.ResponseId) && a.Type == BlockType.text)
            .OrderBy(a => a.Id)
            .Select(a => new { a.ResponseId, a.TextContent })
            .ToListAsync();

        var previewByResponse = previews
            .GroupBy(a => a.ResponseId)
            .ToDictionary(g => g.Key, g => FirstLine(g.First().TextContent));

        var groups = pending
            .GroupBy(r => new { r.Work!.SubjectId, SubjectName = r.Work.Subject!.Name })
            .OrderBy(g => g.Key.SubjectName)
            .Select(g => new PendingSubjectGroupDto(
                g.Key.SubjectId,
                g.Key.SubjectName,
                g.Select(r => new PendingResponseDto(
                    r.Id,
                    g.Key.SubjectId,
                    g.Key.SubjectName,
                    r.Student?.FullName ?? r.SenderName ?? r.SenderEmail,
                    previewByResponse.TryGetValue(r.Id, out var p) ? p : r.EmailSubject,
                    ErrorStatus(r.SendStatus, r.ParseError, r.FormationError, r.SendingError),
                    r.ReceivedAt,
                    r.Student != null)).ToList()))
            .ToList();

        return Ok(groups);
    }

    [HttpGet("responses/{id:long}")]
    public async Task<ActionResult<ResponseDetailDto>> GetById(long id)
    {
        var response = await db.Responses
            .Include(r => r.Student)
            .Include(r => r.Work)
            .Include(r => r.Artifacts).ThenInclude(a => a.RequiredBlock)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (response is null)
        {
            return NotFound();
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == response.WorkId)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
            .ToListAsync();

        var valueByFieldId = response.StudentId is null
            ? new Dictionary<long, string>()
            : await db.WorkKeyFieldValues
                .Where(v => v.WorkId == response.WorkId && v.StudentId == response.StudentId)
                .ToDictionaryAsync(v => v.KeyFieldId, v => v.Value);

        var keyFieldDtos = keyFields
            .Select(f => new ResponseKeyFieldDto(
                f.Id,
                f.Name,
                valueByFieldId.TryGetValue(f.Id, out var value) ? value : null))
            .ToList();

        var dto = new ResponseDetailDto(
            response.Id,
            response.Student?.FullName ?? response.SenderName,
            response.Student?.Email ?? response.SenderEmail,
            response.EmailSubject,
            response.ReceivedAt,
            response.Remarks,
            response.AgentRemarks,
            response.Notes,
            ErrorStatus(response.SendStatus, response.ParseError, response.FormationError, response.SendingError),
            response.ParseError,
            response.FormationError,
            response.SendingError,
            response.SendStatus,
            response.WorkId,
            response.Work!.SubjectId,
            response.Work.Title,
            keyFieldDtos,
            response.Artifacts.Select(a => new ArtifactDto(
                a.Id,
                a.RequiredBlock?.Name ?? string.Empty,
                a.Type,
                a.Source,
                a.TextContent,
                a.AttachmentName,
                a.ZipName,
                a.ZipInnerPath,
                a.RepoUrl,
                a.RepoFilePath,
                a.CommitRef,
                a.Language,
                a.ParseStatus,
                a.ParseError)).ToList());

        return Ok(dto);
    }

    [HttpGet("responses/{id:long}/email")]
    public async Task<ActionResult<ResponseEmailDto>> GetEmail(long id)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null || string.IsNullOrEmpty(response.EmlPath))
        {
            return NotFound();
        }

        var fullPath = Path.GetFullPath(Path.Combine(WorksBaseDir(), response.EmlPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var message = await MimeMessage.LoadAsync(fullPath);

        var text = message.TextBody;
        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            text = Regex.Replace(message.HtmlBody, "<[^>]+>", " ")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&nbsp;", " ")
                .Replace("&amp;", "&");
        }

        var attachments = message.Attachments
            .OfType<MimePart>()
            .Select(p => new EmailAttachmentDto(
                p.FileName ?? "attachment",
                p.ContentType.MimeType,
                ContentLength(p)))
            .ToList();

        return Ok(new ResponseEmailDto(text ?? string.Empty, attachments));
    }

    [HttpGet("responses/{id:long}/email/attachments/{index:int}")]
    public async Task<IActionResult> GetEmailAttachment(long id, int index)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null || string.IsNullOrEmpty(response.EmlPath))
        {
            return NotFound();
        }

        var fullPath = Path.GetFullPath(Path.Combine(WorksBaseDir(), response.EmlPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        var message = await MimeMessage.LoadAsync(fullPath);
        var part = message.Attachments.OfType<MimePart>().ElementAtOrDefault(index);
        if (part is null)
        {
            return NotFound();
        }

        using var content = part.Content?.Open();
        if (content is null)
        {
            return NotFound();
        }

        var memory = new MemoryStream();
        await content.CopyToAsync(memory);
        memory.Position = 0;

        var contentType = part.ContentType.MimeType;
        if (!string.IsNullOrWhiteSpace(part.ContentType.Charset))
        {
            contentType = $"{contentType}; charset={part.ContentType.Charset}";
        }

        return File(memory, contentType);
    }

    [HttpGet("responses/{id:long}/email/attachments/{index:int}/text")]
    public async Task<ActionResult<AttachmentTextDto>> GetEmailAttachmentText(long id, int index)
    {
        var dto = await LoadAttachmentTextAsync(id, index);
        if (dto is null)
        {
            return NotFound();
        }

        return Ok(dto);
    }

    [HttpPost("responses/{id:long}/process")]
    public async Task<ActionResult<ProcessResponseDto>> Process(long id)
    {
        var response = await db.Responses
            .Include(r => r.Work)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (response is null)
        {
            return NotFound();
        }

        var apiKey = configuration["YandexAgent:ApiKey"];
        var modelUri = configuration["YandexAgent:ModelUri"];
        var completionUrl = configuration["YandexAgent:CompletionUrl"]
            ?? "https://llm.api.cloud.yandex.net/foundationModels/v1/completion";

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(modelUri))
        {
            return Problem("YandexAgent не настроен (ApiKey/ModelUri).", statusCode: 500);
        }

        if (modelUri.Contains('<') || modelUri.Contains("folder-id"))
        {
            return Problem("YandexAgent:ModelUri содержит плейсхолдер — укажите реальный ID каталога, например gpt://b1g.../yandexgpt/latest.", statusCode: 500);
        }

        var message = await LoadEmailMessageAsync(id);
        var text = GetEmailText(message);
        var attachments = message is null
            ? new List<EmailAttachmentDto>()
            : message.Attachments.OfType<MimePart>()
                .Select((p, i) => new EmailAttachmentDto(p.FileName ?? "attachment", p.ContentType.MimeType, ContentLength(p)))
                .ToList();

        var keyFieldValues = await LoadKeyFieldValuesAsync(response.WorkId, response.StudentId);

        var context = BuildContext(response.Work!, text, attachments, id, keyFieldValues);

        string? answer;
        try
        {
            answer = await RunAgentAsync(completionUrl, apiKey, modelUri, context);
        }
        catch (Exception ex)
        {
            return Problem($"Ошибка вызова агента: {ex.Message}", statusCode: 502);
        }

        if (string.IsNullOrWhiteSpace(answer))
        {
            return Problem("Агент не вернул текст ответа.", statusCode: 502);
        }

        db.AgentAnswers.Add(new AgentAnswer
        {
            ResponseId = id,
            Text = answer,
            CreatedAt = DateTimeOffset.UtcNow
        });

        response.AgentRemarks = answer;
        await db.SaveChangesAsync();

        return Ok(new ProcessResponseDto(answer));
    }

    [HttpPost("responses/{id:long}/reply")]
    public async Task<IActionResult> Reply(long id, [FromBody] ReplyDto dto)
    {
        var response = await db.Responses
            .Include(r => r.Student)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (response is null)
        {
            return NotFound();
        }

        var toEmail = response.Student?.Email ?? response.SenderEmail;
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return Problem("Не указана почта получателя.", statusCode: 400);
        }

        response.Remarks = dto.Remarks;
        response.Notes = dto.Notes;

        try
        {
            await SendReplyEmailAsync(toEmail, response.EmailSubject, dto.Remarks);
        }
        catch (Exception ex)
        {
            response.SendStatus = SendStatus.failed;
            response.SendingError = ex.Message;
            await db.SaveChangesAsync();
            return Problem($"Не удалось отправить письмо: {ex.Message}", statusCode: 502);
        }

        response.SendStatus = SendStatus.sent;
        response.SentAt = DateTimeOffset.UtcNow;
        response.FormationError = null;
        response.SendingError = null;
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static string ErrorStatus(SendStatus sendStatus, string? parseError, string? formationError, string? sendingError)
    {
        if (parseError != null)
        {
            return "ошибка разбора";
        }

        if (formationError != null)
        {
            return "ошибка формирования";
        }

        if (sendingError != null)
        {
            return "ошибка отправки";
        }

        return sendStatus == SendStatus.sent ? "отправлено" : "ожидает ответа";
    }

    private static string FirstLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                return trimmed;
            }
        }

        return string.Empty;
    }

    private string WorksBaseDir() =>
        Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "Data", "Works"));

    private static long ContentLength(MimePart part)
    {
        try
        {
            using var stream = part.Content?.Open();
            if (stream is null || !stream.CanSeek)
            {
                return 0;
            }

            return stream.Length;
        }
        catch
        {
            return 0;
        }
    }

    private async Task SendReplyEmailAsync(string toEmail, string subject, string body)
    {
        var host = configuration["Smtp:Host"];
        var email = configuration["Smtp:Email"];
        var password = configuration["Smtp:Password"];
        var port = configuration.GetValue<int?>("Smtp:Port") ?? 465;
        var useSsl = configuration.GetValue<bool?>("Smtp:UseSsl") ?? true;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Smtp не настроен (Host/Email/Password).");
        }

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.Auto);
        await client.AuthenticateAsync(email, password);

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(email));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = $"Re: {subject}";
        message.Body = new TextPart("plain") { Text = body };

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }

    private async Task<MimeMessage?> LoadEmailMessageAsync(long id)
    {
        var response = await db.Responses.FindAsync(id);
        if (response is null || string.IsNullOrEmpty(response.EmlPath))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(Path.Combine(WorksBaseDir(), response.EmlPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(fullPath))
        {
            return null;
        }

        return await MimeMessage.LoadAsync(fullPath);
    }

    private static string GetEmailText(MimeMessage? message)
    {
        if (message is null)
        {
            return string.Empty;
        }

        var text = message.TextBody;
        if (string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            text = Regex.Replace(message.HtmlBody, "<[^>]+>", " ")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&nbsp;", " ")
                .Replace("&amp;", "&");
        }

        return text ?? string.Empty;
    }

    private static string BuildContext(
        Work work,
        string emailText,
        List<EmailAttachmentDto> attachments,
        long responseId,
        Dictionary<string, string> keyFieldValues)
    {
        var sb = new StringBuilder();

        var statement = ApplyKeyFieldValues(work.Statement, keyFieldValues);
        var howToCheck = ApplyKeyFieldValues(work.HowToCheck, keyFieldValues);

        sb.AppendLine("Задание (постановка):");
        sb.AppendLine(string.IsNullOrWhiteSpace(statement) ? "(не задано)" : statement);
        sb.AppendLine();

        sb.AppendLine("Инструкция для проверки:");
        sb.AppendLine(string.IsNullOrWhiteSpace(howToCheck) ? "(не задана)" : howToCheck);
        sb.AppendLine();

        sb.AppendLine("Ответ ученика:");
        sb.AppendLine(emailText.Length > 0 ? emailText : "(пусто)");
        sb.AppendLine();

        sb.AppendLine("Доступные файлы (вложения):");
        if (attachments.Count == 0)
        {
            sb.AppendLine("(нет)");
        }
        else
        {
            for (var i = 0; i < attachments.Count; i++)
            {
                sb.AppendLine($"{i}. {attachments[i].FileName} [{attachments[i].ContentType}]");
            }
        }

        sb.AppendLine();
        sb.AppendLine($"response_id = {responseId}");
        sb.AppendLine("Если для проверки нужен текст файла, вызови инструмент get_attachment_text с параметрами response_id и attachment_index (номер файла из списка).");

        return sb.ToString();
    }

    private async Task<Dictionary<string, string>> LoadKeyFieldValuesAsync(long workId, long? studentId)
    {
        var result = new Dictionary<string, string>();

        if (studentId is null)
        {
            return result;
        }

        var keyFields = await db.WorkKeyFields
            .Where(f => f.WorkId == workId)
            .ToListAsync();

        var values = await db.WorkKeyFieldValues
            .Where(v => v.WorkId == workId && v.StudentId == studentId)
            .ToDictionaryAsync(v => v.KeyFieldId, v => v.Value);

        foreach (var field in keyFields)
        {
            if (values.TryGetValue(field.Id, out var value))
            {
                result[field.Name] = value;
            }
        }

        return result;
    }

    private static string ApplyKeyFieldValues(string? text, Dictionary<string, string> values)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text ?? string.Empty;
        }

        return Regex.Replace(text, @"\{\{\s*([^{}]+)\s*\}\}", match =>
        {
            var name = match.Groups[1].Value.Trim();
            return values.TryGetValue(name, out var value) ? value : match.Value;
        });
    }

    private static readonly JsonSerializerOptions LogJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private const string AgentSystemPrompt =
        "Ты — преподаватель, который проверяет ответы учеников на задание. " +
        "Тебе передаются: постановка задания, ответ ученика, инструкция для проверки " +
        "и список доступных файлов (вложений). " +
        "Если для проверки нужен текст какого-либо файла, вызови инструмент get_attachment_text " +
        "с параметрами response_id и attachment_index (номер файла из списка). " +
        "Нужен краткий ответ: руководствуйся инструкцией для проверки, если она есть, "+
        "выдай итоговый и балл или вердикт;" +
        "если инструкции нет скажи что сделано верно, что неверно.";

    private sealed record ToolCallRequest(string Name, JsonObject Arguments, JsonNode Raw);

    private async Task<string?> RunAgentAsync(string completionUrl, string apiKey, string modelUri, string context)
    {
        var messages = new JsonArray
        {
            new JsonObject { ["role"] = "system", ["text"] = AgentSystemPrompt },
            new JsonObject { ["role"] = "user", ["text"] = context }
        };

        for (var i = 0; i < 10; i++)
        {
            var responseJson = await CallCompletionAsync(completionUrl, apiKey, modelUri, messages);

            var text = ExtractText(responseJson);
            var toolCalls = ExtractToolCalls(responseJson);

            if (toolCalls.Count == 0)
            {
                return text;
            }

            messages.Add(CreateToolCallsMessage(toolCalls));

            foreach (var call in toolCalls)
            {
                var result = await ExecuteToolAsync(call.Name, call.Arguments);
                messages.Add(CreateToolResultMessage(call.Name, result));
            }
        }

        return null;
    }

    private async Task<JsonObject> CallCompletionAsync(string url, string apiKey, string modelUri, JsonArray messages)
    {
        var payloadJson = JsonSerializer.Serialize(new
        {
            modelUri,
            completionOptions = new { stream = false, temperature = 0.2 },
            messages,
            tools = BuildTools()
        }, LogJsonOptions);

        logger.LogInformation("YandexGPT запрос: {Payload}", payloadJson);

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.TryAddWithoutValidation("Authorization", $"Api-Key {apiKey}");
        request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

        using var client = httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromMinutes(3);

        using var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        var logBody = body;
        try
        {
            logBody = JsonNode.Parse(body)?.ToJsonString(LogJsonOptions) ?? body;
        }
        catch (JsonException)
        {
            // оставляем сырой ответ, если это не валидный JSON
        }

        logger.LogInformation("YandexGPT ответ (HTTP {Status}): {Body}", (int)response.StatusCode, logBody);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Агент вернул {response.StatusCode}: {body}");
        }

        return JsonNode.Parse(body)?.AsObject() ?? new JsonObject();
    }

    private static JsonArray BuildTools()
    {
        return new JsonArray
        {
            new JsonObject
            {
                ["function"] = new JsonObject
                {
                    ["name"] = "get_attachment_text",
                    ["description"] = "Извлечь текст вложения ответа ученика по номеру файла.",
                    ["parameters"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["response_id"] = new JsonObject { ["type"] = "integer" },
                            ["attachment_index"] = new JsonObject { ["type"] = "integer" }
                        },
                        ["required"] = new JsonArray { "response_id", "attachment_index" }
                    }
                }
            }
        };
    }

    private static JsonObject? GetMessage(JsonObject responseJson)
    {
        var node = responseJson;
        if (node.TryGetPropertyValue("result", out var resultNode) && resultNode is JsonObject resultObject)
        {
            node = resultObject;
        }

        if (!node.TryGetPropertyValue("alternatives", out var alternatives)
            || alternatives is not JsonArray alternativesArray
            || alternativesArray.Count == 0)
        {
            return null;
        }

        return alternativesArray[0] is JsonObject alternative
            && alternative.TryGetPropertyValue("message", out var message)
            && message is JsonObject messageObject
            ? messageObject
            : null;
    }

    private static string? ExtractText(JsonObject responseJson)
    {
        var message = GetMessage(responseJson);
        if (message is null)
        {
            return null;
        }

        return message.TryGetPropertyValue("text", out var textNode)
            && textNode is JsonValue textValue
            && textValue.TryGetValue<string>(out var text)
            ? text
            : null;
    }

    private static List<ToolCallRequest> ExtractToolCalls(JsonObject responseJson)
    {
        var result = new List<ToolCallRequest>();
        var message = GetMessage(responseJson);
        if (message is null
            || !message.TryGetPropertyValue("toolCallList", out var toolCallListNode)
            || toolCallListNode is not JsonObject toolCallListObject
            || !toolCallListObject.TryGetPropertyValue("toolCalls", out var callsNode)
            || callsNode is not JsonArray callsArray)
        {
            return result;
        }

        foreach (var item in callsArray)
        {
            if (item is not JsonObject callObject
                || !callObject.TryGetPropertyValue("functionCall", out var functionCallNode)
                || functionCallNode is not JsonObject functionCall)
            {
                continue;
            }

            var name = functionCall["name"]?.GetValue<string>();
            if (name is null)
            {
                continue;
            }

            var arguments = ParseArguments(functionCall["arguments"]);

            result.Add(new ToolCallRequest(name, arguments, callObject.DeepClone()));
        }

        return result;
    }

    private static JsonObject ParseArguments(JsonNode? argumentsNode)
    {
        if (argumentsNode is JsonObject argumentsObject)
        {
            return argumentsObject;
        }

        if (argumentsNode is JsonValue argumentsValue && argumentsValue.TryGetValue<string>(out var argumentsString))
        {
            try
            {
                return JsonNode.Parse(argumentsString)?.AsObject() ?? new JsonObject();
            }
            catch (JsonException)
            {
                return new JsonObject();
            }
        }

        return new JsonObject();
    }

    private static JsonObject CreateToolCallsMessage(List<ToolCallRequest> calls)
    {
        var array = new JsonArray();
        foreach (var call in calls)
        {
            array.Add(call.Raw.DeepClone());
        }

        return new JsonObject
        {
            ["role"] = "assistant",
            ["toolCallList"] = new JsonObject { ["toolCalls"] = array }
        };
    }

    private static JsonObject CreateToolResultMessage(string name, string content)
    {
        return new JsonObject
        {
            ["role"] = "assistant",
            ["toolResultList"] = new JsonObject
            {
                ["toolResults"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["functionResult"] = new JsonObject
                        {
                            ["name"] = name,
                            ["content"] = content
                        }
                    }
                }
            }
        };
    }

    private async Task<string> ExecuteToolAsync(string name, JsonObject arguments)
    {
        logger.LogInformation("Инструмент {Tool} вызван с аргументами: {Arguments}", name, arguments.ToJsonString(LogJsonOptions));

        string result;
        if (name != "get_attachment_text")
        {
            result = $"Ошибка: неизвестный инструмент '{name}'.";
        }
        else
        {
            var responseId = arguments.TryGetPropertyValue("response_id", out var idNode)
                && idNode is not null
                ? idNode.GetValue<long>()
                : 0;
            var index = arguments.TryGetPropertyValue("attachment_index", out var indexNode)
                && indexNode is not null
                ? indexNode.GetValue<int>()
                : 0;

            var dto = await LoadAttachmentTextAsync(responseId, index);
            if (dto is not null)
            {
                db.AgentFileTexts.Add(new AgentFileText
                {
                    ResponseId = responseId,
                    AttachmentIndex = index,
                    FileName = dto.FileName,
                    ContentType = dto.ContentType,
                    Text = dto.Text,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();

                result = dto.Text;
            }
            else
            {
                result = "Ошибка: вложение не найдено или его текст недоступен.";
            }
        }

        logger.LogInformation("Инструмент {Tool} вернул: {Result}", name, result);
        return result;
    }

    private async Task<AttachmentTextDto?> LoadAttachmentTextAsync(long id, int index)
    {
        var message = await LoadEmailMessageAsync(id);
        if (message is null)
        {
            return null;
        }

        var part = message.Attachments.OfType<MimePart>().ElementAtOrDefault(index);
        if (part is null)
        {
            return null;
        }

        using var content = part.Content?.Open();
        if (content is null)
        {
            return null;
        }

        using var memory = new MemoryStream();
        await content.CopyToAsync(memory);
        var bytes = memory.ToArray();

        var fileName = part.FileName ?? "attachment";
        var contentType = part.ContentType.MimeType;
        var text = FileTextExtractor.ExtractText(bytes, contentType, fileName);

        return new AttachmentTextDto(fileName, contentType, text);
    }
}
