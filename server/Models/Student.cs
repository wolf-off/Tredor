namespace SubjectApi.Models;

public class Student
{
    public long Id { get; set; }
    public string FullName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string? ExternalId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
