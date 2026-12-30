namespace WorldPatch.Application.Issues;

/// <summary>
/// Privacy-safe representation of an issue. Returned to the reporting user
/// immediately after creation; public discovery (M3) will apply additional
/// filtering so only Published issues are ever exposed anonymously.
/// </summary>
public sealed record IssueDto(
    Guid Id,
    string Title,
    string Description,
    int CategoryId,
    Guid ReportedByUserId,
    decimal Latitude,
    decimal Longitude,
    string PublicationStatus,
    string ResolutionStatus,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    byte[] RowVersion);
