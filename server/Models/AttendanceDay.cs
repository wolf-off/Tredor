namespace SubjectApi.Models;

public class AttendanceDay
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public DateOnly Day { get; set; }
    public string? PhotoPath { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Subject? Subject { get; set; }
    public List<AttendanceRecord> Records { get; set; } = new();
}
