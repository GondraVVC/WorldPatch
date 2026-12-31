namespace WorldPatch.Application.Issues;

public interface IIssueModerationService
{
    Task<IReadOnlyList<ModerationQueueItemDto>> GetPendingQueueAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task ApproveAsync(
        Guid issueId,
        Guid moderatorUserId,
        string? reason,
        CancellationToken cancellationToken);

    Task RejectAsync(
        Guid issueId,
        Guid moderatorUserId,
        string reason,
        CancellationToken cancellationToken);

    Task HideAsync(
        Guid issueId,
        Guid moderatorUserId,
        string reason,
        CancellationToken cancellationToken);
}
