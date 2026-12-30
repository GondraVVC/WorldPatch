namespace WorldPatch.Domain.Entities;

/// <summary>
/// Represents an uploaded photo attached to an <see cref="Issue"/>. The
/// actual image bytes live in external storage (see IImageStorage); this
/// entity only tracks metadata and the opaque <see cref="StorageKey"/>
/// needed to retrieve them.
/// </summary>
public sealed class IssueImage
{
    public Guid Id { get; init; }
    public Guid IssueId { get; init; }
    public string StorageKey { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public int FileSizeBytes { get; init; }
    public int SortOrder { get; init; }
    public DateTime CreatedAtUtc { get; init; }
}
