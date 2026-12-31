namespace WorldPatch.Application.Issues;

/// <summary>
/// Represents a nearby published issue candidate to help users avoid
/// submitting duplicate reports.
/// </summary>
public sealed record NearbyIssueSuggestionDto(
    Guid Id,
    string Title,
    int CategoryId,
    decimal Latitude,
    decimal Longitude,
    double DistanceMeters,
    DateTime CreatedAtUtc);
