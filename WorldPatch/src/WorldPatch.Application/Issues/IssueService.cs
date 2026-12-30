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
