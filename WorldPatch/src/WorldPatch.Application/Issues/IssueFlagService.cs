namespace WorldPatch.Application.Issues;

public sealed class IssueFlagService : IIssueFlagService
{
    private const int ReasonMaxLength = 1000;

    private readonly IIssueRepository _issueRepository;
    private readonly IIssueFlagRepository _flagRepository;

    public IssueFlagService(
        IIssueRepository issueRepository,
        IIssueFlagRepository flagRepository)
    {
        _issueRepository = issueRepository;
        _flagRepository = flagRepository;
    }

    public async Task<IssueFlagDto> AddFlagAsync(
        Guid issueId,
        Guid userId,
        CreateIssueFlagRequest request,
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

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Flag reason is required.", nameof(request));
        }

        if (reason.Length > ReasonMaxLength)
        {
            throw new ArgumentException($"Flag reason must be {ReasonMaxLength} characters or fewer.", nameof(request));
        }

        return await _flagRepository.AddAsync(
            issueId,
            userId,
            reason,
            IssueFlagReviewStatus.PendingReview,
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
