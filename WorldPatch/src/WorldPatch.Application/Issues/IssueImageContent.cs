namespace WorldPatch.Application.Issues;

/// <summary>
/// Represents image bytes and content type for secure API file responses.
/// </summary>
public sealed record IssueImageContent(
    string ContentType,
    byte[] Content);
