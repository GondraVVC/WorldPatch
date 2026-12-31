namespace WorldPatch.Application.Issues;

public sealed record IssueFlagModerationStateDto(
    Guid Id,
    string ReviewStatus,
    string IssuePublicationStatus);
