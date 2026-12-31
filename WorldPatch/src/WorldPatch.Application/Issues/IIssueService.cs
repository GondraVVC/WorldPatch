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

    /// <summary>
    /// Returns published issues for public discovery within a bounded map
    /// viewport and optional filters.
    /// </summary>
    Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedIssuesAsync(
        decimal minLatitude,
        decimal maxLatitude,
        decimal minLongitude,
        decimal maxLongitude,
        int? categoryId,
        string? resolutionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns public detail for a published issue, including status history.
    /// </summary>
    /// <exception cref="IssueNotFoundException">Issue does not exist or is not publicly visible.</exception>
    Task<PublicIssueDetailDto> GetPublishedIssueDetailAsync(
        Guid issueId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns nearby published issues to help users detect possible
    /// duplicates before submitting a new report.
    /// </summary>
    Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedSuggestionsAsync(
        decimal latitude,
        decimal longitude,
        int radiusMeters,
        int maxResults,
        CancellationToken cancellationToken);
}
