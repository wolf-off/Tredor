using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record StudentDto(long Id, string? FullName, string? Email, string? ExternalId, DateTimeOffset CreatedAt);

public record SubjectStudentDto(
    long EnrollmentId,
    long StudentId,
    string? FullName,
    string? Email,
    string? ExternalId,
    DateOnly EnrolledAt);

public class StudentUpsertDto
{
    [StringLength(300)]
    public string? FullName { get; set; }

    [EmailAddress]
    [StringLength(300)]
    public string? Email { get; set; }

    [StringLength(200)]
    public string? ExternalId { get; set; }
}

public class EnrollStudentDto : StudentUpsertDto
{
    public DateOnly? EnrolledAt { get; set; }
}

public class ImportStudentsDto
{
    [Required]
    public string Text { get; set; } = default!;
}

public record ImportResultDto(int Imported, List<string> Errors);
