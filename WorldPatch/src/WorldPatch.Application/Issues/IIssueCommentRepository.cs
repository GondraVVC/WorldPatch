namespace WorldPatch.Application.Issues;

public interface IIssueCommentRepository
{
    Task<IReadOnlyList<IssueCommentDto>> GetPublishedByIssueIdAsync(
        Guid issueId,
        CancellationToken cancellationToken);

    Task<IssueCommentDto> AddAsync(
        Guid issueId,
        Guid userId,
        string body,
        string moderationStatus,
        CancellationToken cancellationToken);
}
