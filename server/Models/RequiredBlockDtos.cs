using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record RequiredBlockDto(long Id, string Name, BlockType BlockType, string? Language, bool IsRequired, bool IsUnique, string? Comment);

public class RequiredBlockUpsertDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(200)]
    public string Name { get; set; } = default!;

    [Required]
    public BlockType BlockType { get; set; }

    [StringLength(50)]
    public string? Language { get; set; }

    public bool IsRequired { get; set; }

    public bool IsUnique { get; set; }

    public string? Comment { get; set; }
}
