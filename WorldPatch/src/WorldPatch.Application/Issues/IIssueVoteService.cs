namespace WorldPatch.Application.Issues;

/// <summary>
/// Use cases for adding/removing a user's vote on a published issue.
/// </summary>
public interface IIssueVoteService
{
    Task AddVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);

    Task RemoveVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);
}
