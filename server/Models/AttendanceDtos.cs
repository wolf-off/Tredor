using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record AttendanceDayDto(long Id, DateOnly Day, bool HasPhoto);

public record AttendanceStudentDto(long StudentId, string? FullName, string? Email);

public record AttendanceRecordDto(long DayId, long StudentId, bool Present);

public record AttendanceTableDto(
    List<AttendanceDayDto> Days,
    List<AttendanceStudentDto> Students,
    List<AttendanceRecordDto> Records);

public class AttendanceRecordInputDto
{
    public long StudentId { get; set; }
    public bool Present { get; set; }
}

public class SaveAttendanceDayDto
{
    public DateOnly? Day { get; set; }

    public List<AttendanceRecordInputDto> Records { get; set; } = new();
}

public class SetAttendanceRecordDto
{
    public bool Present { get; set; }
}

public class ImportAttendanceDto
{
    [Required]
    public string Text { get; set; } = default!;

    public DateOnly? Day { get; set; }

    public string? PhotoBase64 { get; set; }
}

public record AttendanceImportResultDto(
    long DayId,
    DateOnly Day,
    int Present,
    int Absent,
    List<string> Errors);

public class RecognizeAttendanceDto
{
    [Required]
    public string PhotoBase64 { get; set; } = default!;
}

public record AttendanceRecognizeResultDto(List<string> Lines);
