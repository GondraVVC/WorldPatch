namespace WorldPatch.Application.Issues;

/// <summary>
/// Default <see cref="IIssueService"/> implementation. Enforces the
/// validation rules for issue creation and editing; persistence-level
/// constraints (e.g. category existence, status enum, lat/lng bounds) are
/// enforced in the database as defense-in-depth.
/// </summary>
public sealed class IssueService : IIssueService
{
    private const int TitleMaxLength = 200;
    private const int DescriptionMaxLength = 2000;
    private const int MinSuggestionRadiusMeters = 1;
    private const int MaxSuggestionRadiusMeters = 5000;
    private const int MinSuggestionMaxResults = 1;
    private const int MaxSuggestionMaxResults = 20;
    private const int MinPage = 1;
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private static readonly HashSet<string> AllowedResolutionStatuses =
    [
        IssueResolutionStatus.Open,
        IssueResolutionStatus.Acknowledged,
        IssueResolutionStatus.InProgress,
        IssueResolutionStatus.Resolved,
        IssueResolutionStatus.Reopened,
    ];

    private readonly IIssueRepository _repository;

    public IssueService(IIssueRepository repository)
    {
        _repository = repository;
    }

    public async Task<IssueDto> CreateIssueAsync(
 CreateIssueRequest request,
        Guid reportedByUserId,
 CancellationToken cancellationToken)
    {
        if (request is null)
        {
     throw new ArgumentNullException(nameof(request));
        }

        if (reportedByUserId == Guid.Empty)
        {
            throw new ArgumentException("ReportedByUserId is required.", nameof(reportedByUserId));
 }

        ValidateFields(request.Title, request.Description, request.CategoryId, request.Latitude, request.Longitude);

 return await _repository.CreateAsync(
     request.Title,
     request.Description,
     request.CategoryId,
            reportedByUserId,
     request.Latitude,
     request.Longitude,
     cancellationToken);
    }

    public async Task<IssueDto> UpdateIssueAsync(
 Guid issueId,
        UpdateIssueRequest request,
        Guid requestingUserId,
 CancellationToken cancellationToken)
    {
        if (request is null)
 {
     throw new ArgumentNullException(nameof(request));
        }

        if (requestingUserId == Guid.Empty)
        {
     throw new ArgumentException("RequestingUserId is required.", nameof(requestingUserId));
 }

 var existing = await _repository.GetByIdAsync(issueId, cancellationToken)
     ?? throw new IssueNotFoundException(issueId);

        if (existing.ReportedByUserId != requestingUserId)
 {
     throw new IssueOwnershipException();
        }

        if (existing.PublicationStatus != IssuePublicationStatus.PendingReview)
        {
     throw new IssueNotEditableException(existing.PublicationStatus);
        }

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion is required.", nameof(request));
        }

        ValidateFields(request.Title, request.Description, request.CategoryId, request.Latitude, request.Longitude);

        var updated = await _repository.UpdateAsync(
     issueId,
            request.Title,
            request.Description,
     request.CategoryId,
     request.Latitude,
            request.Longitude,
            request.RowVersion,
     cancellationToken);

        if (updated is null)
        {
            throw new IssueConcurrencyException();
        }

        return updated;
    }

    public async Task<IReadOnlyList<NearbyIssueSuggestionDto>> GetNearbyPublishedSuggestionsAsync(
        decimal latitude,
        decimal longitude,
        int radiusMeters,
        int maxResults,
        CancellationToken cancellationToken)
    {
        ValidateCoordinates(latitude, longitude);

        if (radiusMeters is < MinSuggestionRadiusMeters or > MaxSuggestionRadiusMeters)
        {
            throw new ArgumentException($"Radius must be between {MinSuggestionRadiusMeters} and {MaxSuggestionRadiusMeters} meters.", nameof(radiusMeters));
        }

        if (maxResults is < MinSuggestionMaxResults or > MaxSuggestionMaxResults)
        {
            throw new ArgumentException($"MaxResults must be between {MinSuggestionMaxResults} and {MaxSuggestionMaxResults}.", nameof(maxResults));
        }

        return await _repository.GetNearbyPublishedAsync(latitude, longitude, radiusMeters, maxResults, cancellationToken);
    }

    public async Task<IReadOnlyList<PublicIssueListItemDto>> GetPublishedIssuesAsync(
        decimal minLatitude,
        decimal maxLatitude,
        decimal minLongitude,
        decimal maxLongitude,
        int? categoryId,
        string? resolutionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        ValidateCoordinates(minLatitude, minLongitude);
        ValidateCoordinates(maxLatitude, maxLongitude);

        if (minLatitude > maxLatitude)
        {
            throw new ArgumentException("minLatitude must be less than or equal to maxLatitude.", nameof(minLatitude));
        }

        if (minLongitude > maxLongitude)
        {
            throw new ArgumentException("minLongitude must be less than or equal to maxLongitude.", nameof(minLongitude));
        }

        if (categoryId is <= 0)
        {
            throw new ArgumentException("categoryId must be greater than zero when provided.", nameof(categoryId));
        }

        if (!string.IsNullOrWhiteSpace(resolutionStatus) && AllowedResolutionStatuses.Contains(resolutionStatus) == false)
        {
            throw new ArgumentException("resolutionStatus is invalid.", nameof(resolutionStatus));
        }

        if (page < MinPage)
        {
            throw new ArgumentException("page must be greater than or equal to 1.", nameof(page));
        }

        if (pageSize is < MinPageSize or > MaxPageSize)
        {
            throw new ArgumentException($"pageSize must be between {MinPageSize} and {MaxPageSize}.", nameof(pageSize));
        }

        var offset = (page - 1) * pageSize;

        return await _repository.GetPublishedInBoundsAsync(
            minLatitude,
            maxLatitude,
            minLongitude,
            maxLongitude,
            categoryId,
            resolutionStatus,
            offset,
            pageSize,
            cancellationToken);
    }

    public async Task<PublicIssueDetailDto> GetPublishedIssueDetailAsync(
        Guid issueId,
        CancellationToken cancellationToken)
    {
        var issue = await _repository.GetByIdAsync(issueId, cancellationToken)
            ?? throw new IssueNotFoundException(issueId);

        if (issue.PublicationStatus != IssuePublicationStatus.Published)
        {
            throw new IssueNotFoundException(issueId);
        }

        var history = await _repository.GetStatusHistoryAsync(issueId, cancellationToken);

        return new PublicIssueDetailDto(
            issue.Id,
            issue.Title,
            issue.Description,
            issue.CategoryId,
            issue.Latitude,
            issue.Longitude,
            issue.ResolutionStatus,
            issue.CreatedAtUtc,
            issue.UpdatedAtUtc,
            history);
    }

    private static void ValidateFields(
        string title,
 string description,
 int categoryId,
        decimal latitude,
        decimal longitude)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
     throw new ArgumentException("Title is required.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
     throw new ArgumentException(
  $"Title must be {TitleMaxLength} characters or fewer.", nameof(title));
 }

 if (string.IsNullOrWhiteSpace(description))
        {
     throw new ArgumentException("Description is required.", nameof(description));
        }

        if (description.Length > DescriptionMaxLength)
        {
     throw new ArgumentException(
  $"Description must be {DescriptionMaxLength} characters or fewer.", nameof(description));
        }

        if (categoryId <= 0)
        {
     throw new ArgumentException("CategoryId is required.", nameof(categoryId));
 }

        ValidateCoordinates(latitude, longitude);
    }

    private static void ValidateCoordinates(decimal latitude, decimal longitude)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentException("Latitude must be between -90 and 90.", nameof(latitude));
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentException("Longitude must be between -180 and 180.", nameof(longitude));
        }
    }
}
