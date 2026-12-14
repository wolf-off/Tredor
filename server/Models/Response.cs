namespace SubjectApi.Models;

public class Response
{
    public long Id { get; set; }
    public long WorkId { get; set; }
    public long? StudentId { get; set; }
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public string? EmlPath { get; set; }
    public string OriginalEmailRef { get; set; } = default!;
    public string EmailSubject { get; set; } = default!;
    public string NormalizedSubject { get; set; } = default!;
    public string MatchedKeyword { get; set; } = default!;
    public DateTimeOffset ReceivedAt { get; set; }
    public string? Remarks { get; set; }
    public string? AgentRemarks { get; set; }
    public string? Notes { get; set; }
    public ParseStatus ParseStatus { get; set; }
    public string? ParseError { get; set; }
    public string? FormationError { get; set; }
    public string? SendingError { get; set; }
    public SendStatus SendStatus { get; set; }
    public DateTimeOffset? SentAt { get; set; }

    public Work? Work { get; set; }
    public Student? Student { get; set; }
    public List<ResponseArtifact> Artifacts { get; set; } = new();
}
