namespace SubjectApi.Models;

public class WorkKeyField
{
    public long Id { get; set; }
    public long WorkId { get; set; }
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public int SortOrder { get; set; }

    public Work? Work { get; set; }
}
