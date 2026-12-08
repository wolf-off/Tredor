namespace SubjectApi.Models;

public class WorkKeyFieldValue
{
    public long Id { get; set; }
    public long WorkId { get; set; }
    public long StudentId { get; set; }
    public long KeyFieldId { get; set; }
    public string Value { get; set; } = default!;
}
