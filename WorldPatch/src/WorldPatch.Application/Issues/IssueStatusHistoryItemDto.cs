namespace WorldPatch.Application.Issues;

/// <summary>
/// Public status-transition history item for an issue detail response.
/// </summary>
public sealed record IssueStatusHistoryItemDto(
    string StatusType,
    string? OldValue,
    string NewValue,
    string? Reason,
    DateTime ChangedAtUtc);
