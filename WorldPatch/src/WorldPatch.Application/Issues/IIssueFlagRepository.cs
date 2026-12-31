namespace WorldPatch.Application.Issues;

public interface IIssueFlagRepository
{
    Task<IssueFlagDto> AddAsync(
        Guid issueId,
        Guid reporterUserId,
        string reason,
        string reviewStatus,
        CancellationToken cancellationToken);
}
