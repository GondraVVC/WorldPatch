namespace WorldPatch.Application.Issues;

/// <summary>
/// Application service for attaching and listing images on an issue.
/// Enforces size, format, and per-issue count limits, and strips
/// identifying metadata (EXIF/ICC/XMP, including GPS) before persisting.
/// </summary>
public interface IIssueImageService
{
    /// <summary>
    /// Validates, decodes, sanitizes, and stores an uploaded image, then
    /// records it against the given issue.
    /// </summary>
    /// <exception cref="IssueNotFoundException">No issue with the given id exists.</exception>
    /// <exception cref="IssueOwnershipException">The requesting user did not report this issue.</exception>
    /// <exception cref="IssueNotEditableException">The issue is no longer Pending.</exception>
    /// <exception cref="IssueImageTooLargeException">The upload exceeds the maximum allowed size.</exception>
    /// <exception cref="IssueImageInvalidFormatException">The bytes do not genuinely decode as a supported image.</exception>
    /// <exception cref="IssueImageLimitExceededException">The issue already has the maximum number of images.</exception>
    Task<IssueImageDto> UploadImageAsync(
        Guid issueId,
 UploadIssueImageRequest request,
 Guid requestingUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns all images attached to the given issue, ordered by SortOrder.
    /// Published issues are publicly listable; unpublished issues are only
    /// listable by the reporting user.
    /// </summary>
    /// <exception cref="IssueNotFoundException">No issue with the given id exists.</exception>
    Task<IReadOnlyList<IssueImageDto>> GetImagesAsync(
        Guid issueId,
        Guid? requestingUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns image bytes for a specific issue image. Published issue images
    /// are publicly retrievable; unpublished issue images are only retrievable
    /// by the reporting user.
    /// </summary>
    /// <exception cref="IssueNotFoundException">No issue or image with the given id exists.</exception>
    Task<IssueImageContent> GetImageContentAsync(
        Guid issueId,
        Guid imageId,
        Guid? requestingUserId,
        CancellationToken cancellationToken);
}
