namespace WorldPatch.Application.Issues;

public sealed class IssueFlagService : IIssueFlagService
{
    private const int MinPage = 1;
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;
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

    public async Task<IReadOnlyList<ModerationIssueFlagQueueItemDto>> GetPendingQueueAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page < MinPage)
        {
            throw new ArgumentException("page must be greater than or equal to 1.", nameof(page));
        }

        if (pageSize is < MinPageSize or > MaxPageSize)
        {
            throw new ArgumentException($"pageSize must be between {MinPageSize} and {MaxPageSize}.", nameof(pageSize));
        }

        var offset = (page - 1) * pageSize;
        return await _flagRepository.GetPendingQueueAsync(offset, pageSize, cancellationToken);
    }

    public Task MarkReviewedAsync(
        Guid flagId,
        Guid moderatorUserId,
        CancellationToken cancellationToken)
        => ApplyDecisionAsync(
            flagId,
            moderatorUserId,
            IssueFlagReviewStatus.Reviewed,
            "reviewed",
            cancellationToken);

    public Task MarkRejectedAsync(
        Guid flagId,
        Guid moderatorUserId,
        CancellationToken cancellationToken)
        => ApplyDecisionAsync(
            flagId,
            moderatorUserId,
            IssueFlagReviewStatus.Rejected,
            "rejected",
            cancellationToken);

    private async Task ApplyDecisionAsync(
        Guid flagId,
        Guid moderatorUserId,
        string newStatus,
        string actionLabel,
        CancellationToken cancellationToken)
    {
        if (moderatorUserId == Guid.Empty)
        {
            throw new ArgumentException("ModeratorUserId is required.", nameof(moderatorUserId));
        }

        var state = await _flagRepository.GetModerationStateAsync(flagId, cancellationToken)
            ?? throw new IssueFlagNotFoundException(flagId);

        if (state.IssuePublicationStatus != IssuePublicationStatus.Published)
        {
            throw new IssueFlagNotFoundException(flagId);
        }

        if (state.ReviewStatus != IssueFlagReviewStatus.PendingReview)
        {
            throw new IssueModerationConflictException(
                $"Issue flag cannot be marked '{actionLabel}' while review status is '{state.ReviewStatus}'.");
        }

        var applied = await _flagRepository.ApplyReviewDecisionAsync(
            flagId,
            IssueFlagReviewStatus.PendingReview,
            newStatus,
            cancellationToken);

        if (!applied)
        {
            throw new IssueModerationConflictException(
                "Issue flag moderation decision could not be applied due to concurrent status change.");
        }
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
