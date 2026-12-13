using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record SubjectDto(long Id, string Name, string? Folder, bool Sync, string? Description, DateTimeOffset CreatedAt);

public class SubjectUpsertDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(500)]
    public string Name { get; set; } = default!;

    [StringLength(100)]
    public string? Folder { get; set; }

    public bool Sync { get; set; }

    public string? Description { get; set; }
}
