namespace WorldPatch.Application.Issues;

/// <summary>
/// Data access for issues and their status history. Implemented by
/// Infrastructure using Dapper.
/// </summary>
public interface IIssueRepository
{
    /// <summary>
    /// Inserts a new issue with status <see cref="IssueStatus.Pending"/> and
    /// a matching initial status history entry, in a single transaction.
    /// Returns the persisted representation.
    /// </summary>
    Task<IssueDto> CreateAsync(
 string title,
        string description,
        int categoryId,
 Guid reportedByUserId,
        decimal latitude,
        decimal longitude,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns the issue with the given id, or null if it does not exist.
    /// </summary>
    Task<IssueDto?> GetByIdAsync(Guid issueId, CancellationToken cancellationToken);

    /// <summary>
    /// Updates the editable fields of an existing issue and bumps
    /// UpdatedAtUtc. Callers must have already verified ownership and status
    /// eligibility. Update only succeeds when the current RowVersion matches
    /// the expected value.
    /// </summary>
    Task<IssueDto?> UpdateAsync(
        Guid issueId,
 string title,
        string description,
        int categoryId,
 decimal latitude,
 decimal longitude,
 byte[] expectedRowVersion,
 CancellationToken cancellationToken);
}
