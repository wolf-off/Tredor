namespace SubjectApi.Models;

public class AttendanceRecord
{
    public long Id { get; set; }
    public long DayId { get; set; }
    public long StudentId { get; set; }
    public bool Present { get; set; }

    public AttendanceDay? Day { get; set; }
    public Student? Student { get; set; }
}
