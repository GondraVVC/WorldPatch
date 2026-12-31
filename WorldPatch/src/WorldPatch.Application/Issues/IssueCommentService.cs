namespace WorldPatch.Application.Issues;

public sealed class IssueCommentService : IIssueCommentService
{
    private const int CommentBodyMaxLength = 2000;

    private readonly IIssueRepository _issueRepository;
    private readonly IIssueCommentRepository _commentRepository;

    public IssueCommentService(
        IIssueRepository issueRepository,
        IIssueCommentRepository commentRepository)
    {
        _issueRepository = issueRepository;
        _commentRepository = commentRepository;
    }

    public async Task<IReadOnlyList<IssueCommentDto>> GetPublishedCommentsAsync(
        Guid issueId,
        CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);
        return await _commentRepository.GetPublishedByIssueIdAsync(issueId, cancellationToken);
    }

    public async Task<IssueCommentDto> AddCommentAsync(
        Guid issueId,
        Guid userId,
        CreateIssueCommentRequest request,
        CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId is required.", nameof(userId));
        }

        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var body = request.Body?.Trim();
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Comment body is required.", nameof(request));
        }

        if (body.Length > CommentBodyMaxLength)
        {
            throw new ArgumentException($"Comment body must be {CommentBodyMaxLength} characters or fewer.", nameof(request));
        }

        return await _commentRepository.AddAsync(
            issueId,
            userId,
            body,
            IssueCommentModerationStatus.Published,
            cancellationToken);
    }

    private async Task EnsurePublishedIssueAsync(Guid issueId, CancellationToken cancellationToken)
    {
        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
            ?? throw new IssueNotFoundException(issueId);

        if (issue.PublicationStatus != IssuePublicationStatus.Published)
        {
            throw new IssueNotFoundException(issueId);
        }
    }
}
