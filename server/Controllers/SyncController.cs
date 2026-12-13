using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubjectApi.Data;
using SubjectApi.Models;
using SubjectApi.Services;

namespace SubjectApi.Controllers;

[ApiController]
[Route("api/sync")]
public class SyncController(AppDbContext db, SyncService syncService) : ControllerBase
{
    [HttpGet("tree")]
    public async Task<ActionResult<IEnumerable<SyncSubjectDto>>> Tree()
    {
        var subjects = await db.Subjects
            .Where(s => s.Sync)
            .OrderBy(s => s.Name)
            .ToListAsync();

        var works = await db.Works
            .Where(w => w.Sync)
            .OrderBy(w => w.DueAt)
            .Select(w => new { w.Id, w.SubjectId, w.Title, w.EmailSubjectKeyword })
            .ToListAsync();

        var result = subjects
            .Select(s => new SyncSubjectDto(
                s.Id,
                s.Name,
                s.Folder,
                works.Where(w => w.SubjectId == s.Id)
                    .Select(w => new SyncWorkDto(w.Id, w.Title, w.EmailSubjectKeyword))
                    .ToList()))
            .ToList();

        return Ok(result);
    }

    [HttpGet("status")]
    public async Task<ActionResult<SyncStatusDto>> Status()
    {
        var status = await db.SyncStatuses.FirstOrDefaultAsync();

        return Ok(ToDto(status, syncService.IsRunning));
    }

    [HttpPost("start")]
    public async Task<ActionResult<SyncStatusDto>> Start()
    {
        if (!syncService.TryStart())
        {
            return Conflict(new { message = "Синхронизация уже выполняется." });
        }

        var status = await db.SyncStatuses.FirstOrDefaultAsync();

        return Ok(ToDto(status, true));
    }

    private static SyncStatusDto ToDto(SyncStatus? status, bool running)
    {
        if (status is null)
        {
            return new SyncStatusDto(running, null, null, 0, 0, null);
        }

        return new SyncStatusDto(
            running,
            status.StartedAt,
            status.FinishedAt,
            status.CreatedCount,
            status.NotCreatedCount,
            status.Error);
    }
}
