namespace SecureCloudStorage.Models;

public sealed class StoredFileRecord
{
    public Guid Id { get; init; }
    public Guid OwnerUserId { get; init; }
    public required string OriginalFileName { get; init; }
    public required string BlobName { get; init; }
    public required string ContentType { get; init; }
    public long SizeInBytes { get; init; }
    public required byte[] EncryptedFileKey { get; init; }
    public required byte[] FileKeyNonce { get; init; }
    public required byte[] FileKeyTag { get; init; }
    public required byte[] FileNonce { get; init; }
    public required byte[] FileTag { get; init; }
    public DateTimeOffset UploadedAt { get; init; }
}
