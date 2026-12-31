namespace WorldPatch.Application.Issues;

public interface IIssueFollowerService
{
    Task AddFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);

    Task RemoveFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken);
}
