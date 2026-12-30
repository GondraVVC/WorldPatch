using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using WorldPatch.Application.Images;

namespace WorldPatch.Application.Issues;

/// <summary>
/// Default <see cref="IIssueImageService"/> implementation. Only the
/// reporting user may attach images, and only while the issue is Pending.
/// Uploaded bytes are decoded with ImageSharp to defeat MIME-type spoofing
/// (a file claiming to be a JPEG must actually decode as an image), then
/// re-encoded without EXIF/ICC/XMP metadata (stripping GPS/device data
/// before the image is ever publicly exposed) and downscaled if oversized.
/// </summary>
public sealed class IssueImageService : IIssueImageService
{
    public const int MaxUploadSizeBytes = 10 * 1024 * 1024;
    public const int MaxImagesPerIssue = 5;
    public const int MaxDimensionPixels = 2048;

    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp",
    };

    private readonly IIssueRepository _issueRepository;
    private readonly IIssueImageRepository _imageRepository;
    private readonly IImageStorage _imageStorage;

    public IssueImageService(
        IIssueRepository issueRepository,
        IIssueImageRepository imageRepository,
        IImageStorage imageStorage)
    {
        _issueRepository = issueRepository;
 _imageRepository = imageRepository;
        _imageStorage = imageStorage;
    }

    public async Task<IssueImageDto> UploadImageAsync(
        Guid issueId,
        UploadIssueImageRequest request,
        Guid requestingUserId,
 CancellationToken cancellationToken)
    {
        if (request is null)
 {
     throw new ArgumentNullException(nameof(request));
        }

        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
     ?? throw new IssueNotFoundException(issueId);

        if (issue.ReportedByUserId != requestingUserId)
        {
     throw new IssueOwnershipException();
 }

 if (issue.PublicationStatus != IssuePublicationStatus.PendingReview)
 {
     throw new IssueNotEditableException(issue.PublicationStatus);
        }

        if (request.Content is null || request.Content.Length == 0)
        {
     throw new ArgumentException("Image content is required.", nameof(request));
 }

 if (request.Content.Length > MaxUploadSizeBytes)
        {
     throw new IssueImageTooLargeException(MaxUploadSizeBytes);
 }

 var existingCount = await _imageRepository.CountByIssueIdAsync(issueId, cancellationToken);
        if (existingCount >= MaxImagesPerIssue)
        {
     throw new IssueImageLimitExceededException(MaxImagesPerIssue);
        }

        var (sanitizedBytes, contentType, fileExtension) = SanitizeImage(request.Content);

 var storageKey = await _imageStorage.SaveAsync(sanitizedBytes, fileExtension, cancellationToken);

        var record = await _imageRepository.AddAsync(
     issueId,
     storageKey,
            contentType,
     sanitizedBytes.Length,
     cancellationToken);

 return ToDto(record);
    }

    public async Task<IReadOnlyList<IssueImageDto>> GetImagesAsync(
        Guid issueId,
        Guid? requestingUserId,
        CancellationToken cancellationToken)
    {
        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
     ?? throw new IssueNotFoundException(issueId);

        EnsureCanReadIssueImages(issue, requestingUserId);

        var records = await _imageRepository.GetByIssueIdAsync(issue.Id, cancellationToken);
        return records.Select(ToDto).ToList();
    }

    public async Task<IssueImageContent> GetImageContentAsync(
        Guid issueId,
        Guid imageId,
        Guid? requestingUserId,
        CancellationToken cancellationToken)
    {
        var issue = await _issueRepository.GetByIdAsync(issueId, cancellationToken)
            ?? throw new IssueNotFoundException(issueId);

        EnsureCanReadIssueImages(issue, requestingUserId);

        var imageRecord = await _imageRepository.GetByIdAsync(imageId, cancellationToken);
        if (imageRecord is null || imageRecord.IssueId != issueId)
        {
            throw new IssueNotFoundException(issueId);
        }

        var content = await _imageStorage.GetAsync(imageRecord.StorageKey, cancellationToken);
        if (content is null)
        {
            throw new IssueNotFoundException(issueId);
        }

        return new IssueImageContent(imageRecord.ContentType, content);
    }

    /// <summary>
    /// Decodes the uploaded bytes to confirm they are a genuine image
    /// (rejecting spoofed Content-Type headers), strips all metadata, and
    /// downscales images larger than <see cref="MaxDimensionPixels"/> on
    /// their longest side. Always re-encodes as JPEG for a consistent,
    /// minimal-metadata output format.
    /// </summary>
    private static (byte[] Bytes, string ContentType, string FileExtension) SanitizeImage(byte[] content)
    {
        using var stream = new MemoryStream(content);

        Image image;
        try
        {
     image = Image.Load(stream);
 }
 catch (IssueImageInvalidFormatException)
        {
     throw;
 }
        catch (Exception)
 {
     // ImageSharp throws UnknownImageFormatException / InvalidImageContentException
     // (among others) for bytes that do not genuinely decode as an image.
     throw new IssueImageInvalidFormatException();
        }

 var detectedFormat = image.Metadata.DecodedImageFormat;
        if (!IsSupportedFormat(detectedFormat?.DefaultMimeType))
        {
     image.Dispose();
     throw new IssueImageInvalidFormatException();
 }

 using (image)
        {
     // Strip all metadata (EXIF/ICC/XMP, including GPS/device data) before
     // the image is ever persisted or exposed publicly.
            image.Metadata.ExifProfile = null;
     image.Metadata.IccProfile = null;
     image.Metadata.XmpProfile = null;

     if (image.Width > MaxDimensionPixels || image.Height > MaxDimensionPixels)
     {
         image.Mutate(ctx => ctx.Resize(new ResizeOptions
  {
      Mode = ResizeMode.Max,
      Size = new Size(MaxDimensionPixels, MaxDimensionPixels),
  }));
            }

     using var output = new MemoryStream();
     image.Save(output, new JpegEncoder());
     return (output.ToArray(), "image/jpeg", ".jpg");
 }
    }

    private static bool IsSupportedFormat(string? mimeType)
        => mimeType is not null && SupportedContentTypes.Contains(mimeType);

    private static void EnsureCanReadIssueImages(IssueDto issue, Guid? requestingUserId)
    {
        if (issue.PublicationStatus != IssuePublicationStatus.Published && issue.ReportedByUserId != requestingUserId)
        {
            throw new IssueNotFoundException(issue.Id);
        }
    }

    private static string BuildImageContentUrl(IssueImageRecord record)
        => $"/api/v1/issues/{record.IssueId}/images/{record.Id}/content";

    private static IssueImageDto ToDto(IssueImageRecord record) => new(
        record.Id,
        record.IssueId,
        BuildImageContentUrl(record),
        record.ContentType,
        record.FileSizeBytes,
        record.SortOrder,
        record.CreatedAtUtc);
}
