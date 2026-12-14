namespace SubjectApi.Models;

public class AgentFileText
{
    public long Id { get; set; }
    public long ResponseId { get; set; }
    public int AttachmentIndex { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public string Text { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
}
