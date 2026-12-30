namespace WorldPatch.Application.Issues;

/// <summary>
/// Privacy-safe representation of an uploaded issue image. <see cref="Url"/>
/// points to a secured API endpoint that enforces publication/ownership
/// visibility rules before serving image bytes.
/// </summary>
public sealed record IssueImageDto(
    Guid Id,
    Guid IssueId,
    string Url,
    string ContentType,
    int FileSizeBytes,
    int SortOrder,
    DateTime CreatedAtUtc);
