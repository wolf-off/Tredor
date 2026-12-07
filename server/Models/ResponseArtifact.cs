namespace SubjectApi.Models;

public class ResponseArtifact
{
    public long Id { get; set; }
    public long ResponseId { get; set; }
    public long RequiredBlockId { get; set; }
    public BlockType Type { get; set; }
    public ArtifactSource? Source { get; set; }
    public string? TextContent { get; set; }
    public string? AttachmentName { get; set; }
    public string? ZipName { get; set; }
    public string? ZipInnerPath { get; set; }
    public string? RepoUrl { get; set; }
    public string? RepoFilePath { get; set; }
    public string? CommitRef { get; set; }
    public string? Language { get; set; }
    public ParseStatus ParseStatus { get; set; }
    public string? ParseError { get; set; }

    public Response? Response { get; set; }
    public RequiredBlock? RequiredBlock { get; set; }
}
