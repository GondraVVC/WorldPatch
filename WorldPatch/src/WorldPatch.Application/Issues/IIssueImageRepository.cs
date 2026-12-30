namespace WorldPatch.Application.Issues;

/// <summary>
/// Persisted representation of an issue image record (before URL resolution).
/// </summary>
public sealed record IssueImageRecord(
    Guid Id,
    Guid IssueId,
    string StorageKey,
    string ContentType,
    int FileSizeBytes,
    int SortOrder,
    DateTime CreatedAtUtc);

/// <summary>
/// Data access for issue images. Implemented by Infrastructure using Dapper.
/// </summary>
public interface IIssueImageRepository
{
    /// <summary>
    /// Returns the number of images currently attached to the given issue.
    /// </summary>
    Task<int> CountByIssueIdAsync(Guid issueId, CancellationToken cancellationToken);

    /// <summary>
    /// Inserts a new image record for the issue, assigning it the next
    /// available sort order, and returns the persisted representation.
    /// </summary>
    Task<IssueImageRecord> AddAsync(
        Guid issueId,
        string storageKey,
        string contentType,
        int fileSizeBytes,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns all images for the given issue, ordered by SortOrder.
    /// </summary>
    Task<IReadOnlyList<IssueImageRecord>> GetByIssueIdAsync(Guid issueId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns an image record by image id, or null when not found.
    /// </summary>
    Task<IssueImageRecord?> GetByIdAsync(Guid imageId, CancellationToken cancellationToken);
}
