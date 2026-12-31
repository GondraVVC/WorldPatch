namespace WorldPatch.Application.Issues;

public interface IIssueFlagService
{
    Task<IssueFlagDto> AddFlagAsync(
        Guid issueId,
        Guid userId,
        CreateIssueFlagRequest request,
        CancellationToken cancellationToken);
}
