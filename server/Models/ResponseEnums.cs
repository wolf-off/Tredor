namespace SubjectApi.Models;

public enum ParseStatus
{
    pending,
    parsing,
    parsed,
    failed
}

public enum SendStatus
{
    not_sent,
    sent,
    failed
}

public enum ArtifactSource
{
    zip,
    git
}
