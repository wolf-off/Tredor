using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record WorkKeyFieldDto(long Id, string Name, string? Description, int SortOrder);

public class WorkKeyFieldUpsertDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(200)]
    [RegularExpression("^[a-zA-Z_][a-zA-Z0-9_]*$", ErrorMessage = "Name must start with a letter or underscore and contain only letters, digits and underscores.")]
    public string Name { get; set; } = default!;

    public string? Description { get; set; }

    public int SortOrder { get; set; }
}
