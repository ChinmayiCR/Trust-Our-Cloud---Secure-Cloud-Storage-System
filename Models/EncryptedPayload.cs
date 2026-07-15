namespace SecureCloudStorage.Models;

public sealed class EncryptedPayload
{
    public required byte[] CipherText { get; init; }
    public required byte[] WrappedFileKey { get; init; }
    public required byte[] KeyNonce { get; init; }
    public required byte[] KeyTag { get; init; }
    public required byte[] FileNonce { get; init; }
    public required byte[] FileTag { get; init; }
}
