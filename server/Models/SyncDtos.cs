namespace SubjectApi.Models;

public record SyncWorkDto(long Id, string Title, string EmailSubjectKeyword);

public record SyncSubjectDto(long Id, string Name, string? Folder, List<SyncWorkDto> Works);

public record SyncStatusDto(
    bool Running,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    int CreatedCount,
    int NotCreatedCount,
    string? Error);
