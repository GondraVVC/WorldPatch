namespace WorldPatch.Application.Issues;

public interface IIssueCommentService
{
    Task<IReadOnlyList<IssueCommentDto>> GetPublishedCommentsAsync(
        Guid issueId,
        CancellationToken cancellationToken);

    Task<IssueCommentDto> AddCommentAsync(
        Guid issueId,
        Guid userId,
        CreateIssueCommentRequest request,
        CancellationToken cancellationToken);
}
