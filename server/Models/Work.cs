namespace SubjectApi.Models;

public class Work
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public WorkType Type { get; set; }
    public string Title { get; set; } = default!;
    public string Statement { get; set; } = default!;
    public string HowToCheck { get; set; } = default!;
    public DateOnly DueAt { get; set; }
    public string EmailSubjectKeyword { get; set; } = default!;
    public bool Sync { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Subject? Subject { get; set; }
}
