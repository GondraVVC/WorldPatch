namespace WorldPatch.Infrastructure.Images;

/// <summary>
/// Strongly typed options bound from configuration section "ImageStorage".
/// </summary>
public sealed class ImageStorageOptions
{
    public const string SectionName = "ImageStorage";

    /// <summary>
    /// Absolute or relative (to the app's content root) folder where uploaded
    /// images are written. Served statically via <see cref="RequestPath"/>.
    /// </summary>
    public string RootPath { get; set; } = "App_Data/IssueImages";

    /// <summary>
    /// The URL path prefix under which stored images are served, e.g.
    /// "/issue-images". Combined with a stored file's relative path to
    /// produce the public URL returned to clients.
    /// </summary>
    public string RequestPath { get; set; } = "/issue-images";
}
