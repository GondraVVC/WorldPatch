namespace WorldPatch.Application.Issues;

/// <summary>
/// Public-safe issue detail for published issue discovery.
/// </summary>
public sealed record PublicIssueDetailDto(
    Guid Id,
    string Title,
    string Description,
    int CategoryId,
    decimal Latitude,
    decimal Longitude,
    string ResolutionStatus,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<IssueStatusHistoryItemDto> StatusHistory);
