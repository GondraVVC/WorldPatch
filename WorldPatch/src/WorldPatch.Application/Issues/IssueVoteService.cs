namespace WorldPatch.Application.Issues;

/// <summary>
/// Enforces voting rules: only authenticated users can vote, and only on
/// published issues. Add/remove operations are idempotent.
/// </summary>
public sealed class IssueVoteService : IIssueVoteService
{
    private readonly IIssueRepository _issueRepository;
    private readonly IIssueVoteRepository _voteRepository;

    public IssueVoteService(IIssueRepository issueRepository, IIssueVoteRepository voteRepository)
    {
        _issueRepository = issueRepository;
        _voteRepository = voteRepository;
    }

    public async Task AddVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId is required.", nameof(userId));
        }

        await _voteRepository.AddVoteAsync(issueId, userId, cancellationToken);
    }

    public async Task RemoveVoteAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId is required.", nameof(userId));
        }

        await _voteRepository.RemoveVoteAsync(issueId, userId, cancellationToken);
    }

    private async Task<IssueDto> EnsurePublishedIssueAsync(Guid issueId, CancellationToken cancellationToken)
    {
        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
            ?? throw new IssueNotFoundException(issueId);

        if (issue.PublicationStatus != IssuePublicationStatus.Published)
        {
            throw new IssueNotFoundException(issueId);
        }

        return issue;
    }
}
