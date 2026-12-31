namespace WorldPatch.Application.Issues;

/// <summary>
/// Persistence operations for per-user issue votes.
/// </summary>
public interface IIssueVoteRepository
{
    /// <summary>
    /// Adds a vote for the issue/user pair if it does not already exist.
    /// Must be idempotent.
    /// </summary>
    Task AddVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a vote for the issue/user pair if it exists.
    /// Must be idempotent.
    /// </summary>
    Task RemoveVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);
}
