namespace SubjectApi.Models;

public class RequiredBlock
{
    public long Id { get; set; }
    public long WorkId { get; set; }
    public string Name { get; set; } = default!;
    public BlockType BlockType { get; set; }
    public string? Language { get; set; }
    public bool IsRequired { get; set; }
    public bool IsUnique { get; set; }
    public string? Comment { get; set; }

    public Work? Work { get; set; }
}
