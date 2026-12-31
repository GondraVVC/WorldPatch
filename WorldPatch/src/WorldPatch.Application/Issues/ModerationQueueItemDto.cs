namespace WorldPatch.Application.Issues;

/// <summary>
/// Represents a pending issue awaiting moderation review.
/// </summary>
public sealed record ModerationQueueItemDto(
    Guid Id,
    string Title,
    string Description,
    int CategoryId,
    decimal Latitude,
    decimal Longitude,
    DateTime CreatedAtUtc);
