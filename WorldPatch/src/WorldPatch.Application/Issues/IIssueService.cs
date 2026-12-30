namespace WorldPatch.Application.Issues;

/// <summary>
/// Application service for issue use cases. Validates input and applies
/// business rules before delegating persistence to the repository.
/// </summary>
public interface IIssueService
{
    Task<IssueDto> CreateIssueAsync(
        CreateIssueRequest request,
        Guid reportedByUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Edits an existing issue. Only the reporting user may edit, and only
    /// while the issue is still "Pending".
    /// </summary>
    /// <exception cref="IssueNotFoundException">No issue with the given id exists.</exception>
    /// <exception cref="IssueOwnershipException">The requesting user did not report this issue.</exception>
    /// <exception cref="IssueNotEditableException">The issue is no longer in an editable status.</exception>
    Task<IssueDto> UpdateIssueAsync(
        Guid issueId,
        UpdateIssueRequest request,
 Guid requestingUserId,
        CancellationToken cancellationToken);
}
