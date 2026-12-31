namespace WorldPatch.Application.Issues;

public interface IIssueFlagRepository
{
    Task<IssueFlagDto> AddAsync(
        Guid issueId,
        Guid reporterUserId,
        string reason,
        string reviewStatus,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
        int offset,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IssueFlagModerationStateDto?> GetModerationStateAsync(
        Guid flagId,
        CancellationToken cancellationToken);

    Task<bool> ApplyReviewDecisionAsync(
        Guid flagId,
        string expectedCurrentStatus,
        string newStatus,
        CancellationToken cancellationToken);
}
