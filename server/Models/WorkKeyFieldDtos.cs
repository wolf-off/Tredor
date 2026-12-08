using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record WorkKeyFieldDto(long Id, string Name, string? Description);

public record WorkKeyFieldListItemDto(long Id, string Name, string? Description, int AssignedStudents, int TotalStudents);

public class WorkKeyFieldUpsertDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(200)]
    [RegularExpression("^[a-zA-Z_][a-zA-Z0-9_]*$", ErrorMessage = "Название должно начинаться с буквы или _ и содержать только буквы, цифры и _.")]
    public string Name { get; set; } = default!;

    public string? Description { get; set; }
}
