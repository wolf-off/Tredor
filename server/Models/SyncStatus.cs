namespace SubjectApi.Models;

public class SyncStatus
{
    public long Id { get; set; }
    public bool Running { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int CreatedCount { get; set; }
    public int NotCreatedCount { get; set; }
    public string? Error { get; set; }
}
