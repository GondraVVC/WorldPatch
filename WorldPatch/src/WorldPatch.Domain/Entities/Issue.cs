namespace WorldPatch.Domain.Entities;

/// <summary>
/// Represents a reported public-space problem (e.g. broken streetlight,
/// damaged sidewalk). Classified by <see cref="Category"/>, located via
/// latitude/longitude, and owned by the reporting <see cref="User"/>.
/// New issues start in the "Pending" status and require moderator approval
/// (M5) before becoming publicly discoverable (M3).
/// </summary>
public sealed class Issue
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int CategoryId { get; init; }
    public Guid ReportedByUserId { get; init; }
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public string PublicationStatus { get; init; } = string.Empty;
    public string ResolutionStatus { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}
