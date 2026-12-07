namespace SubjectApi.Models;

public class Enrollment
{
    public long Id { get; set; }
    public long SubjectId { get; set; }
    public long StudentId { get; set; }
    public DateOnly EnrolledAt { get; set; }

    public Subject? Subject { get; set; }
    public Student? Student { get; set; }
}
