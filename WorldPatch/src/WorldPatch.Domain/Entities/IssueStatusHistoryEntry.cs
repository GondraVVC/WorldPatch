namespace WorldPatch.Domain.Entities;

/// <summary>
/// Records a single status transition for an <see cref="Issue"/>, forming
/// an append-only audit trail used by moderation (M5) and detail pages (M3).
/// </summary>
public sealed class IssueStatusHistoryEntry
{
    public int Id { get; init; }
    public Guid IssueId { get; init; }
    public string Status { get; init; } = string.Empty;
    public Guid ChangedByUserId { get; init; }
    public DateTime ChangedAtUtc { get; init; }
}
