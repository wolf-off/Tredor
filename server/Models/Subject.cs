namespace SubjectApi.Models;

public class Subject
{
    public long Id { get; set; }
    public string Name { get; set; } = default!;
    public string? Folder { get; set; }
    public bool Sync { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
