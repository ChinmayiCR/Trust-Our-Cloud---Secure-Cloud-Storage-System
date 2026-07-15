using System.Security.Cryptography;
using SecureCloudStorage.Models;

namespace SecureCloudStorage.Services;

public sealed class EncryptionService
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _masterKey = RandomNumberGenerator.GetBytes(KeySize);

    public EncryptedPayload Encrypt(byte[] plainBytes)
    {
        var fileKey = RandomNumberGenerator.GetBytes(KeySize);
        var fileNonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipherText = new byte[plainBytes.Length];
        var fileTag = new byte[TagSize];

        using (var fileAes = new AesGcm(fileKey))
        {
            fileAes.Encrypt(fileNonce, plainBytes, cipherText, fileTag);
        }

        var keyNonce = RandomNumberGenerator.GetBytes(NonceSize);
        var wrappedFileKey = new byte[fileKey.Length];
        var keyTag = new byte[TagSize];

        using (var keyAes = new AesGcm(_masterKey))
        {
            keyAes.Encrypt(keyNonce, fileKey, wrappedFileKey, keyTag);
        }

        return new EncryptedPayload
        {
            CipherText = cipherText,
            WrappedFileKey = wrappedFileKey,
            KeyNonce = keyNonce,
            KeyTag = keyTag,
            FileNonce = fileNonce,
            FileTag = fileTag
        };
    }

    public byte[] Decrypt(StoredFileRecord fileRecord, byte[] cipherText)
    {
        var fileKey = new byte[fileRecord.EncryptedFileKey.Length];
        using (var keyAes = new AesGcm(_masterKey))
        {
            keyAes.Decrypt(fileRecord.FileKeyNonce, fileRecord.EncryptedFileKey, fileRecord.FileKeyTag, fileKey);
        }

        var plainBytes = new byte[cipherText.Length];
        using (var fileAes = new AesGcm(fileKey))
        {
            fileAes.Decrypt(fileRecord.FileNonce, cipherText, fileRecord.FileTag, plainBytes);
        }

        return plainBytes;
    }
}
