using System.ComponentModel.DataAnnotations;

namespace SubjectApi.Models;

public record PendingResponseDto(
    long Id,
    long SubjectId,
    string SubjectName,
    string? StudentName,
    string Preview,
    string ErrorStatus,
    DateTimeOffset ReceivedAt,
    bool HasStudent);

public record PendingSubjectGroupDto(
    long SubjectId,
    string SubjectName,
    List<PendingResponseDto> Responses);

public record ArtifactDto(
    long Id,
    string RequiredBlockName,
    BlockType Type,
    ArtifactSource? Source,
    string? TextContent,
    string? AttachmentName,
    string? ZipName,
    string? ZipInnerPath,
    string? RepoUrl,
    string? RepoFilePath,
    string? CommitRef,
    string? Language,
    ParseStatus ParseStatus,
    string? ParseError);

public record ResponseKeyFieldDto(long Id, string Name, string? Value);

public record ResponseDetailDto(
    long Id,
    string? StudentName,
    string? StudentEmail,
    string EmailSubject,
    DateTimeOffset ReceivedAt,
    string? Remarks,
    string? AgentRemarks,
    string? Notes,
    string ErrorStatus,
    string? ParseError,
    string? FormationError,
    string? SendingError,
    SendStatus SendStatus,
    long WorkId,
    long SubjectId,
    string WorkTitle,
    List<ResponseKeyFieldDto> KeyFields,
    List<ArtifactDto> Artifacts);

public record EmailAttachmentDto(string FileName, string ContentType, long Size);

public record ResponseEmailDto(string Text, List<EmailAttachmentDto> Attachments);

public record AttachmentTextDto(string FileName, string ContentType, string Text);

public record ProcessResponseDto(string AgentRemarks);

public class ReplyDto
{
    [Required(AllowEmptyStrings = false)]
    [StringLength(10000)]
    public string Remarks { get; set; } = default!;

    [StringLength(10000)]
    public string? Notes { get; set; }
}
