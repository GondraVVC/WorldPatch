namespace WorldPatch.Application.Issues;

/// <summary>
/// Public-safe issue listing item for anonymous discovery endpoints.
/// Contains no owner identity fields.
/// </summary>
public sealed record PublicIssueListItemDto(
    Guid Id,
    string Title,
    int CategoryId,
    decimal Latitude,
    decimal Longitude,
    string ResolutionStatus,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
