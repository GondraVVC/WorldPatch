namespace WorldPatch.Application.Issues;

public interface IIssueFlagService
{
    Task<IssueFlagDto> AddFlagAsync(
        Guid issueId,
        Guid userId,
        CreateIssueFlagRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task MarkReviewedAsync(
        Guid flagId,
        Guid moderatorUserId,
        CancellationToken cancellationToken);

    Task MarkRejectedAsync(
        Guid flagId,
        Guid moderatorUserId,
        CancellationToken cancellationToken);
}
