namespace SecureCloudStorage.Services;

public sealed class CloudStorageService
{
    private readonly string _storageRoot;

    public CloudStorageService(IWebHostEnvironment environment)
    {
        _storageRoot = Path.Combine(environment.ContentRootPath, "Storage", "Cloud");
        Directory.CreateDirectory(_storageRoot);
    }

    public async Task<string> SaveAsync(byte[] encryptedBytes, CancellationToken cancellationToken)
    {
        var blobName = $"{Guid.NewGuid():N}.blob";
        var blobPath = Path.Combine(_storageRoot, blobName);
        await File.WriteAllBytesAsync(blobPath, encryptedBytes, cancellationToken);
        return blobName;
    }

    public Task<byte[]?> ReadAsync(string blobName, CancellationToken cancellationToken)
    {
        var blobPath = Path.Combine(_storageRoot, blobName);
        if (!File.Exists(blobPath))
        {
            return Task.FromResult<byte[]?>(null);
        }

        return ReadExistingAsync(blobPath, cancellationToken);
    }

    public Task DeleteIfExistsAsync(string blobName)
    {
        var blobPath = Path.Combine(_storageRoot, blobName);
        if (File.Exists(blobPath))
        {
            File.Delete(blobPath);
        }

        return Task.CompletedTask;
    }

    private static async Task<byte[]?> ReadExistingAsync(string blobPath, CancellationToken cancellationToken)
    {
        return await File.ReadAllBytesAsync(blobPath, cancellationToken);
    }
}
