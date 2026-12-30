namespace WorldPatch.Application.Images;

/// <summary>
/// Persists processed image bytes and retrieves them by storage key.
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
    /// Gets previously stored bytes for a storage key.
    /// </summary>
    Task<byte[]?> GetAsync(string storageKey, CancellationToken cancellationToken);
}
