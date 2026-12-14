using System.Text;
using System.Text.RegularExpressions;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Util;

namespace SubjectApi.Services;

public class SyncService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SyncService> _logger;
    private int _running;

    public SyncService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IWebHostEnvironment env,
        ILogger<SyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _env = env;
        _logger = logger;
    }

    public bool IsRunning => Volatile.Read(ref _running) != 0;

    public bool TryStart()
    {
        if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
        {
            return false;
        }

        _ = Task.Run(RunAsync);
        return true;
    }

    private async Task RunAsync()
    {
        try
        {
            await DoSyncAsync();
        }
        finally
        {
            Volatile.Write(ref _running, 0);
        }
    }

    private async Task DoSyncAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var status = await db.SyncStatuses.FirstOrDefaultAsync();
        if (status is null)
        {
            status = new SyncStatus { Id = 1 };
            db.SyncStatuses.Add(status);
        }

        status.Running = true;
        status.StartedAt = DateTimeOffset.UtcNow;
        status.FinishedAt = null;
        status.CreatedCount = 0;
        status.NotCreatedCount = 0;
        status.Error = null;
        await db.SaveChangesAsync();

        _logger.LogInformation("Синхронизация начата.");

        int created = 0;
        int skipped = 0;
        ImapClient? client = null;

        try
        {
            var imapHost = _configuration["Imap:Host"];
            var imapEmail = _configuration["Imap:Email"];
            var imapPassword = _configuration["Imap:Password"];
            var imapPort = _configuration.GetValue<int?>("Imap:Port") ?? 993;
            var imapUseSsl = _configuration.GetValue<bool?>("Imap:UseSsl") ?? true;
            var forwarderEmail = _configuration["Imap:ForwarderEmail"] ?? string.Empty;

            if (string.IsNullOrWhiteSpace(imapHost)
                || string.IsNullOrWhiteSpace(imapEmail)
                || string.IsNullOrWhiteSpace(imapPassword))
            {
                throw new InvalidOperationException("Настройки почты не заполнены.");
            }

            var subjects = await db.Subjects
                .Where(s => s.Sync)
                .OrderBy(s => s.Name)
                .ToListAsync();

            var works = await db.Works
                .Where(w => w.Sync)
                .ToListAsync();

            var worksBySubject = works
                .GroupBy(w => w.SubjectId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(w => w.EmailSubjectKeyword.Length).ToList());

            client = new ImapClient();
            client.CheckCertificateRevocation = false;
            await client.ConnectAsync(
                imapHost,
                imapPort,
                imapUseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.Auto);
            await client.AuthenticateAsync(imapEmail, imapPassword);

            var worksBaseDir = WorksBaseDir();
            var processed = new HashSet<string>();
            var emlQueue = new List<(Response Response, string FolderName, string Keyword, MimeMessage Message)>();
            var seenQueue = new List<(IMailFolder Folder, UniqueId Uid)>();

            foreach (var subject in subjects)
            {
                if (!worksBySubject.TryGetValue(subject.Id, out var subjectWorks) || subjectWorks.Count == 0)
                {
                    continue;
                }

                var folderName = string.IsNullOrWhiteSpace(subject.Folder) ? "INBOX" : subject.Folder.Trim();
                var folder = await client.GetFolderAsync(folderName);
                await folder.OpenAsync(FolderAccess.ReadWrite);

                var unseen = await folder.SearchAsync(SearchQuery.NotSeen);
                foreach (var uid in unseen)
                {
                    var message = await folder.GetMessageAsync(uid);
                    var subjectText = FixEncoding(message.Subject ?? string.Empty) ?? string.Empty;
                    var (senderName, senderEmail) = GetSender(message, forwarderEmail);

                    var work = subjectWorks.FirstOrDefault(w => SubjectContainsKeyword(subjectText, w.EmailSubjectKeyword));
                    if (work is null)
                    {
                        skipped++;
                        LogResult(senderEmail, subjectText, "не создан (нет ключевого слова)");
                        continue;
                    }

                    if (senderEmail is null)
                    {
                        skipped++;
                        LogResult(senderEmail, subjectText, "не создан (нет отправителя)");
                        continue;
                    }

                    var enrolledStudents = db.Enrollments
                        .Where(e => e.SubjectId == subject.Id)
                        .Select(e => e.Student!);

                    var student = await enrolledStudents.FirstOrDefaultAsync(
                        s => s.Email != null && s.Email.ToLower() == senderEmail.ToLower());

                    if (student is null)
                    {
                        student = await FindStudentByNameAsync(enrolledStudents, senderName);
                    }

                    var originalEmailRef = string.IsNullOrWhiteSpace(message.MessageId)
                        ? $"{folder.FullName}:{uid}"
                        : message.MessageId;

                    var dedupeKey = student is null
                        ? $"W{work.Id}|E{senderEmail}|{originalEmailRef}"
                        : $"W{work.Id}|S{student.Id}|{originalEmailRef}";

                    if (!processed.Add(dedupeKey))
                    {
                        continue;
                    }

                    var exists = student is null
                        ? await db.Responses.AnyAsync(r =>
                            r.WorkId == work.Id
                            && r.StudentId == null
                            && r.SenderEmail == senderEmail
                            && r.OriginalEmailRef == originalEmailRef)
                        : await db.Responses.AnyAsync(r =>
                            r.WorkId == work.Id
                            && r.StudentId == student.Id
                            && r.OriginalEmailRef == originalEmailRef);

                    if (exists)
                    {
                        seenQueue.Add((folder, uid));
                        LogResult(senderEmail, subjectText, "уже создан ранее");
                        continue;
                    }

                    var response = new Response
                    {
                        WorkId = work.Id,
                        StudentId = student?.Id,
                        SenderName = senderName,
                        SenderEmail = senderEmail,
                        OriginalEmailRef = originalEmailRef,
                        EmailSubject = subjectText,
                        NormalizedSubject = NormalizeSubject(subjectText),
                        MatchedKeyword = work.EmailSubjectKeyword,
                        ReceivedAt = (message.Date != default ? message.Date : DateTimeOffset.UtcNow).ToUniversalTime(),
                        ParseStatus = ParseStatus.pending,
                        SendStatus = SendStatus.not_sent
                    };
                    db.Responses.Add(response);
                    created++;

                    emlQueue.Add((response, folderName, work.EmailSubjectKeyword, message));

                    seenQueue.Add((folder, uid));
                    LogResult(senderEmail, subjectText, student is null ? "создан (без студента)" : "создан");
                }
            }

            await db.SaveChangesAsync();

            foreach (var (folder, uid) in seenQueue)
            {
                await folder.AddFlagsAsync(uid, MessageFlags.Seen, true);
            }

            foreach (var item in emlQueue)
            {
                item.Response.EmlPath = SaveEml(worksBaseDir, item.FolderName, item.Keyword, item.Response.Id, item.Message);
            }

            status.Running = false;
            status.FinishedAt = DateTimeOffset.UtcNow;
            status.CreatedCount = created;
            status.NotCreatedCount = skipped;
            await db.SaveChangesAsync();

            _logger.LogInformation(
                "Синхронизация завершена: создано {Created}, не создано {NotCreated}.",
                created,
                skipped);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Синхронизация завершилась с ошибкой.");

            try
            {
                db.ChangeTracker.Clear();
                var freshStatus = await db.SyncStatuses.FirstOrDefaultAsync(s => s.Id == status.Id) ?? status;
                freshStatus.Running = false;
                freshStatus.FinishedAt = DateTimeOffset.UtcNow;
                freshStatus.CreatedCount = created;
                freshStatus.NotCreatedCount = skipped;
                freshStatus.Error = ex.Message;
                await db.SaveChangesAsync();
            }
            catch
            {
                // Игнорируем ошибку сохранения статуса при аварийном завершении.
            }
        }
        finally
        {
            client?.Disconnect(true);
        }
    }

    private static bool SubjectContainsKeyword(string subject, string keyword)
    {
        return !string.IsNullOrWhiteSpace(keyword)
            && subject.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<Student?> FindStudentByNameAsync(IQueryable<Student> students, string? senderName)
    {
        if (string.IsNullOrWhiteSpace(senderName))
        {
            return null;
        }

        var senderTokens = ImportUtil.NameTokens(senderName);
        if (senderTokens.Length < 2)
        {
            return null;
        }

        var candidates = await students
            .Where(s => s.FullName != null)
            .ToListAsync();

        var matches = candidates
            .Where(s => MatchesTwoWords(senderTokens, ImportUtil.NameTokens(s.FullName)))
            .ToList();

        return matches.Count == 1 ? matches[0] : null;
    }

    private static bool MatchesTwoWords(string[] senderTokens, string[] studentTokens)
    {
        if (studentTokens.Length == 0)
        {
            return false;
        }

        var set = new HashSet<string>(studentTokens, StringComparer.Ordinal);
        return senderTokens.Count(set.Contains) >= 2;
    }

    private static (string? Name, string? Email) GetSender(MimeMessage message, string forwarderEmail)
    {
        var from = message.From.Mailboxes.FirstOrDefault();
        var name = FixEncoding(from?.Name)?.Trim();
        var email = from?.Address?.Trim();

        if (string.IsNullOrWhiteSpace(email))
        {
            return (name, null);
        }

        if (!string.IsNullOrWhiteSpace(forwarderEmail)
            && string.Equals(email, forwarderEmail, StringComparison.OrdinalIgnoreCase))
        {
            var (forwardedName, forwardedEmail) = ParseForwardedSender(message);
            if (forwardedEmail is not null)
            {
                return (string.IsNullOrWhiteSpace(forwardedName) ? name : forwardedName, forwardedEmail);
            }
        }

        return (name, email);
    }

    private static (string? Name, string? Email) ParseForwardedSender(MimeMessage message)
    {
        var text = FixEncoding(GetMessageText(message));
        if (string.IsNullOrWhiteSpace(text))
        {
            return (null, null);
        }

        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("От:", StringComparison.OrdinalIgnoreCase))
            {
                var (name, email) = ParseNameEmail(trimmed[3..].Trim());
                if (email is not null)
                {
                    return (name, email);
                }
            }
        }

        return (null, null);
    }

    private static (string? Name, string? Email) ParseNameEmail(string value)
    {
        string? email = null;
        string? namePart;

        var lt = value.IndexOf('<');
        var gt = value.IndexOf('>');

        if (lt >= 0 && gt > lt)
        {
            email = value.Substring(lt + 1, gt - lt - 1).Trim();
            namePart = value[..lt].Trim();
        }
        else
        {
            namePart = value.Trim();
        }

        namePart = namePart.Trim('"').Trim();
        if (string.IsNullOrWhiteSpace(namePart))
        {
            namePart = null;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            email = null;
        }

        return (namePart, email);
    }

    private static string? GetMessageText(MimeMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.TextBody))
        {
            return message.TextBody;
        }

        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            var text = Regex.Replace(message.HtmlBody, "<[^>]+>", " ");
            return text
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&nbsp;", " ")
                .Replace("&amp;", "&");
        }

        return null;
    }

    // Исправляет «кашу» из-за того, что текст в кодировке Windows-1251 был прочитан как Latin-1:
    // символы U+00C0..U+00FF обратно отображаются в кириллицу (А-я).
    private static string? FixEncoding(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        var mojibake = 0;
        foreach (var ch in text)
        {
            var cp = (int)ch;
            if (cp is >= 0xC0 and <= 0xFF)
            {
                mojibake++;
            }
        }

        if (mojibake < 2 || mojibake * 2 < text.Length)
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            var cp = (int)ch;
            if (cp is >= 0xC0 and <= 0xFF)
            {
                sb.Append(cp <= 0xDF ? (char)(0x0410 + (cp - 0xC0)) : (char)(0x0430 + (cp - 0xE0)));
            }
            else
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    private static string NormalizeSubject(string? subject)
    {
        var s = subject ?? string.Empty;

        while (true)
        {
            var trimmed = s.TrimStart();
            if (trimmed.StartsWith("Re:", StringComparison.OrdinalIgnoreCase))
            {
                s = trimmed[3..];
                continue;
            }

            if (trimmed.StartsWith("Fwd:", StringComparison.OrdinalIgnoreCase))
            {
                s = trimmed[4..];
                continue;
            }

            if (trimmed.StartsWith("Fw:", StringComparison.OrdinalIgnoreCase))
            {
                s = trimmed[3..];
                continue;
            }

            if (trimmed.StartsWith("Ответ:", StringComparison.OrdinalIgnoreCase))
            {
                s = trimmed["Ответ:".Length..];
                continue;
            }

            break;
        }

        return s.Trim();
    }

    private void LogResult(string? sender, string subject, string result)
    {
        _logger.LogInformation("{Sender} | {Subject} | {Result}", sender ?? "-", subject, result);
    }

    private string WorksBaseDir() =>
        Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "..", "Data", "Works"));

    private static string SaveEml(string worksBaseDir, string folderName, string keyword, long responseId, MimeMessage message)
    {
        var folderSegment = SanitizeSegment(folderName);
        var keywordSegment = SanitizeSegment(keyword);

        var dir = Path.Combine(worksBaseDir, folderSegment, keywordSegment);
        Directory.CreateDirectory(dir);

        var fileName = $"{responseId}.eml";
        message.WriteTo(Path.Combine(dir, fileName));

        return $"{folderSegment}/{keywordSegment}/{fileName}";
    }

    private static string SanitizeSegment(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "_";
        }

        var result = value.Trim();
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            result = result.Replace(c, '_');
        }

        return result;
    }
}
