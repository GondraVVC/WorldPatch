namespace WorldPatch.Application.Issues;

public sealed class IssueModerationService : IIssueModerationService
{
    private const int MinPage = 1;
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private readonly IIssueRepository _issueRepository;
    private readonly IIssueModerationRepository _moderationRepository;

    public IssueModerationService(
        IIssueRepository issueRepository,
        IIssueModerationRepository moderationRepository)
    {
        _issueRepository = issueRepository;
        _moderationRepository = moderationRepository;
    }

    public async Task<IReadOnlyList<ModerationQueueItemDto>> GetPendingQueueAsync(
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
        return await _moderationRepository.GetPendingQueueAsync(offset, pageSize, cancellationToken);
    }

    public Task ApproveAsync(
        Guid issueId,
        Guid moderatorUserId,
        string? reason,
        CancellationToken cancellationToken)
        => ApplyDecisionAsync(
            issueId,
            moderatorUserId,
            IssuePublicationStatus.PendingReview,
            IssuePublicationStatus.Published,
            "Approve",
            reason,
            cancellationToken,
            requiresReason: false);

    public Task RejectAsync(
        Guid issueId,
        Guid moderatorUserId,
        string reason,
        CancellationToken cancellationToken)
        => ApplyDecisionAsync(
            issueId,
            moderatorUserId,
            IssuePublicationStatus.PendingReview,
            IssuePublicationStatus.Rejected,
            "Reject",
            reason,
            cancellationToken,
            requiresReason: true);

    public Task HideAsync(
        Guid issueId,
        Guid moderatorUserId,
        string reason,
        CancellationToken cancellationToken)
        => ApplyDecisionAsync(
            issueId,
            moderatorUserId,
            IssuePublicationStatus.Published,
            IssuePublicationStatus.Hidden,
            "Hide",
            reason,
            cancellationToken,
            requiresReason: true);

    private async Task ApplyDecisionAsync(
        Guid issueId,
        Guid moderatorUserId,
        string expectedCurrentStatus,
        string newStatus,
        string action,
        string? reason,
        CancellationToken cancellationToken,
        bool requiresReason)
    {
        if (moderatorUserId == Guid.Empty)
        {
            throw new ArgumentException("ModeratorUserId is required.", nameof(moderatorUserId));
        }

        if (requiresReason && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required for this moderation decision.", nameof(reason));
        }

        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
            ?? throw new IssueNotFoundException(issueId);

        if (issue.PublicationStatus != expectedCurrentStatus)
        {
            throw new IssueModerationConflictException(
                $"Issue cannot be transitioned from '{issue.PublicationStatus}' using '{action}'.");
        }

        var applied = await _moderationRepository.ApplyPublicationDecisionAsync(
            issueId,
            moderatorUserId,
            expectedCurrentStatus,
            newStatus,
            action,
            reason,
            cancellationToken);

        if (!applied)
        {
            throw new IssueModerationConflictException(
                "Issue moderation decision could not be applied due to concurrent status change.");
        }
    }
}
