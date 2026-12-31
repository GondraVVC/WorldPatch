namespace WorldPatch.Application.Issues;

public sealed class IssueFollowerService : IIssueFollowerService
{
    private readonly IIssueRepository _issueRepository;
    private readonly IIssueFollowerRepository _followerRepository;

    public IssueFollowerService(
        IIssueRepository issueRepository,
        IIssueFollowerRepository followerRepository)
    {
        _issueRepository = issueRepository;
        _followerRepository = followerRepository;
    }

    public async Task AddFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId is required.", nameof(userId));
        }

        await _followerRepository.AddFollowerAsync(issueId, userId, cancellationToken);
    }

    public async Task RemoveFollowerAsync(Guid issueId, Guid userId, CancellationToken cancellationToken)
    {
        await EnsurePublishedIssueAsync(issueId, cancellationToken);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId is required.", nameof(userId));
        }

        await _followerRepository.RemoveFollowerAsync(issueId, userId, cancellationToken);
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
