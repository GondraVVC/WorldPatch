namespace WorldPatch.Application.Issues;

public sealed record IssueFlagDto(
    Guid Id,
    Guid IssueId,
    Guid ReporterUserId,
    string Reason,
    string ReviewStatus,
    DateTime CreatedAtUtc);
