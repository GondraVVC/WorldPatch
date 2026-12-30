namespace WorldPatch.Application.Issues;

/// <summary>
/// Privacy-safe representation of an uploaded issue image. <see cref="Url"/>
/// is resolved via IImageStorage and points at the static file serving
/// endpoint configured in the Host.
/// </summary>
public sealed record IssueImageDto(
    Guid Id,
    Guid IssueId,
    string Url,
    string ContentType,
    int FileSizeBytes,
    int SortOrder,
    DateTime CreatedAtUtc);
