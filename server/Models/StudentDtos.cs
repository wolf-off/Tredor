using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record StudentDto(long Id, string FullName, string Email, string? ExternalId, DateTimeOffset CreatedAt);

public record SubjectStudentDto(
    long EnrollmentId,
    long StudentId,
    string FullName,
    string Email,
    string? ExternalId,
    DateOnly EnrolledAt);

public class StudentUpsertDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(300)]
    public string FullName { get; set; } = default!;

    [Required(AllowEmptyStrings = false)]
    [EmailAddress]
    [StringLength(300)]
    public string Email { get; set; } = default!;

    [StringLength(200)]
    public string? ExternalId { get; set; }
}

public class EnrollStudentDto : StudentUpsertDto
{
    public DateOnly? EnrolledAt { get; set; }
}
