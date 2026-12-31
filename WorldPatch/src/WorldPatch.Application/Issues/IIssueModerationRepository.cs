namespace WorldPatch.Application.Issues;

public interface IIssueModerationRepository
{
    Task<IReadOnlyList<ModerationQueueItemDto>> GetPendingQueueAsync(
        int offset,
        int pageSize,
        CancellationToken cancellationToken);

    Task<bool> ApplyPublicationDecisionAsync(
        Guid issueId,
        Guid moderatorUserId,
        string expectedCurrentStatus,
        string newStatus,
        string action,
        string? reason,
        CancellationToken cancellationToken);
}
