using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record WorkDto(
    long Id,
    long SubjectId,
    WorkType Type,
    string Title,
    string Statement,
    string HowToCheck,
    DateOnly DueAt,
    string EmailSubjectKeyword,
    bool Sync,
    string? Description,
    DateTimeOffset CreatedAt);

public class WorkUpsertDto
{
    [Required]
    public WorkType Type { get; set; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(500)]
    public string Title { get; set; } = default!;

    [Required(AllowEmptyStrings = false)]
    public string Statement { get; set; } = default!;

    [Required(AllowEmptyStrings = false)]
    public string HowToCheck { get; set; } = default!;

    public DateOnly DueAt { get; set; }

    [Required(AllowEmptyStrings = false)]
    [StringLength(500)]
    public string EmailSubjectKeyword { get; set; } = default!;

    public bool Sync { get; set; }

    public string? Description { get; set; }
}
