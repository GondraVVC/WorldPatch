namespace WorldPatch.Application.Issues;

public sealed record IssueCommentDto(
    Guid Id,
    Guid IssueId,
    Guid UserId,
    string Body,
    string ModerationStatus,
    DateTime CreatedAtUtc);
