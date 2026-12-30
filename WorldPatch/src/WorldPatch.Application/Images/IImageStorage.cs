namespace WorldPatch.Application.Images;

/// <summary>
/// Persists processed image bytes and resolves a public-facing URL for them.
/// Abstracted so the Infrastructure layer can provide a local-disk
/// implementation now and a cloud storage (e.g. Azure Blob) implementation
/// later, without any change to Application-layer callers.
/// </summary>
public interface IImageStorage
{
    /// <summary>
    /// Saves the given bytes under a new storage key and returns that key.
    /// </summary>
    Task<string> SaveAsync(
        byte[] content,
        string fileExtension,
        CancellationToken cancellationToken);

    /// <summary>
    /// Resolves a storage key into a URL the client can use to fetch the image.
    /// </summary>
    string GetPublicUrl(string storageKey);
}
