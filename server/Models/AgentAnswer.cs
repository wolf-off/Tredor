namespace SubjectApi.Models;

public class AgentAnswer
{
    public long Id { get; set; }
    public long ResponseId { get; set; }
    public string Text { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
}
