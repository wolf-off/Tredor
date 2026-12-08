using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record KeyFieldValueMatrixDto(
    long WorkId,
    List<long> KeyFieldIds,
    List<string> KeyFieldNames,
    List<MatrixStudentDto> Students);

public record MatrixStudentDto(
    long StudentId,
    string? FullName,
    string? Email,
    List<MatrixValueDto> Values);

public record MatrixValueDto(long KeyFieldId, string? Value);

public record StudentKeyFieldValuesDto(
    long StudentId,
    string? FullName,
    string? Email,
    List<KeyFieldValueDto> Values);

public record KeyFieldValueDto(long KeyFieldId, string KeyFieldName, string? Value);

public class KeyFieldValueInputDto
{
    [Range(1, long.MaxValue)]
    public long KeyFieldId { get; set; }

    public string? Value { get; set; }
}

public class ImportTextDto
{
    [Required]
    public string Text { get; set; } = default!;
}
