using Microsoft.Extensions.Options;
using WorldPatch.Application.Images;

namespace WorldPatch.Infrastructure.Images;

/// <summary>
/// Local-disk <see cref="IImageStorage"/> implementation. Stores files under
/// <see cref="ImageStorageOptions.RootPath"/> using a randomly generated
/// file name (never the client-supplied file name, avoiding path traversal
/// or collision issues) and resolves public URLs via the static file
/// serving configured in Program.cs for <see cref="ImageStorageOptions.RequestPath"/>.
/// Swappable for a cloud storage implementation (e.g. Azure Blob) later by
/// providing an alternate <see cref="IImageStorage"/> registration.
/// </summary>
public sealed class LocalDiskImageStorage : IImageStorage
{
    private readonly ImageStorageOptions _options;

    public LocalDiskImageStorage(IOptions<ImageStorageOptions> options)
    {
 _options = options.Value;
    }

    public async Task<string> SaveAsync(byte[] content, string fileExtension, CancellationToken cancellationToken)
    {
 Directory.CreateDirectory(_options.RootPath);

 var fileName = $"{Guid.NewGuid():N}{fileExtension}";
        var fullPath = Path.Combine(_options.RootPath, fileName);

 await File.WriteAllBytesAsync(fullPath, content, cancellationToken);

        return fileName;
    }

    public async Task<byte[]?> GetAsync(string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = Path.Combine(_options.RootPath, storageKey);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        return await File.ReadAllBytesAsync(fullPath, cancellationToken);
    }
}
