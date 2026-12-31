namespace WorldPatch.Application.Issues;

public sealed record ModerationIssueFlagQueueItemDto(
    Guid Id,
    Guid IssueId,
    string IssueTitle,
    string Reason,
    DateTime CreatedAtUtc);
