using SecureCloudStorage.Models;

namespace SecureCloudStorage.Services;

public sealed class FileService
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;

    private readonly InMemoryStore _store;
    private readonly EncryptionService _encryptionService;
    private readonly CloudStorageService _cloudStorageService;

    public FileService(InMemoryStore store, EncryptionService encryptionService, CloudStorageService cloudStorageService)
    {
        _store = store;
        _encryptionService = encryptionService;
        _cloudStorageService = cloudStorageService;
    }

    public async Task<UploadResult> UploadAsync(UserAccount owner, IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > MaxUploadBytes)
        {
            throw new InvalidOperationException("Files larger than 10 MB are not allowed in this demo.");
        }

        await using var input = file.OpenReadStream();
        using var memory = new MemoryStream();
        await input.CopyToAsync(memory, cancellationToken);
        var plainBytes = memory.ToArray();

        var encryptedPayload = _encryptionService.Encrypt(plainBytes);
        var blobName = await _cloudStorageService.SaveAsync(encryptedPayload.CipherText, cancellationToken);

        var fileRecord = new StoredFileRecord
        {
            Id = Guid.NewGuid(),
            OwnerUserId = owner.Id,
            OriginalFileName = Path.GetFileName(file.FileName),
            BlobName = blobName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeInBytes = file.Length,
            EncryptedFileKey = encryptedPayload.WrappedFileKey,
            FileKeyNonce = encryptedPayload.KeyNonce,
            FileKeyTag = encryptedPayload.KeyTag,
            FileNonce = encryptedPayload.FileNonce,
            FileTag = encryptedPayload.FileTag,
            UploadedAt = DateTimeOffset.UtcNow
        };

        _store.Files[fileRecord.Id] = fileRecord;

        return new UploadResult(
            fileRecord.Id,
            fileRecord.OriginalFileName,
            owner.Username,
            fileRecord.SizeInBytes,
            fileRecord.ContentType,
            fileRecord.UploadedAt);
    }

    public IReadOnlyList<FileSummary> ListFilesForUser(UserAccount user)
    {
        var ownedFiles = _store.Files.Values
            .Where(file => file.OwnerUserId == user.Id)
            .Select(file => ToSummary(file, canEdit: true));

        var sharedFiles = _store.GetSharesForUser(user.Id)
            .Join(
                _store.Files.Values,
                share => share.FileId,
                file => file.Id,
                (share, file) => ToSummary(file, share.CanEdit));

        return ownedFiles
            .Concat(sharedFiles)
            .OrderByDescending(file => file.UploadedAt)
            .ToList();
    }

    public async Task<UploadResult?> ReplaceAsync(UserAccount requester, Guid fileId, IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > MaxUploadBytes)
        {
            throw new InvalidOperationException("Files larger than 10 MB are not allowed in this demo.");
        }

        if (!_store.Files.TryGetValue(fileId, out var currentFile) || !CanEdit(requester, currentFile))
        {
            return null;
        }

        await using var input = file.OpenReadStream();
        using var memory = new MemoryStream();
        await input.CopyToAsync(memory, cancellationToken);
        var plainBytes = memory.ToArray();

        var encryptedPayload = _encryptionService.Encrypt(plainBytes);
        var newBlobName = await _cloudStorageService.SaveAsync(encryptedPayload.CipherText, cancellationToken);
        await _cloudStorageService.DeleteIfExistsAsync(currentFile.BlobName);

        var updatedFile = new StoredFileRecord
        {
            Id = currentFile.Id,
            OwnerUserId = currentFile.OwnerUserId,
            OriginalFileName = Path.GetFileName(file.FileName),
            BlobName = newBlobName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            SizeInBytes = file.Length,
            EncryptedFileKey = encryptedPayload.WrappedFileKey,
            FileKeyNonce = encryptedPayload.KeyNonce,
            FileKeyTag = encryptedPayload.KeyTag,
            FileNonce = encryptedPayload.FileNonce,
            FileTag = encryptedPayload.FileTag,
            UploadedAt = DateTimeOffset.UtcNow
        };

        _store.Files[fileId] = updatedFile;

        var ownerName = _store.Users.TryGetValue(updatedFile.OwnerUserId, out var owner)
            ? owner.Username
            : "Unknown";

        return new UploadResult(
            updatedFile.Id,
            updatedFile.OriginalFileName,
            ownerName,
            updatedFile.SizeInBytes,
            updatedFile.ContentType,
            updatedFile.UploadedAt);
    }

    public async Task<DownloadResult?> DownloadAsync(UserAccount requester, Guid fileId, CancellationToken cancellationToken)
    {
        if (!_store.Files.TryGetValue(fileId, out var fileRecord) || !CanRead(requester, fileRecord))
        {
            return null;
        }

        var encryptedBytes = await _cloudStorageService.ReadAsync(fileRecord.BlobName, cancellationToken);
        if (encryptedBytes is null)
        {
            return null;
        }

        var plainBytes = _encryptionService.Decrypt(fileRecord, encryptedBytes);
        return new DownloadResult(plainBytes, fileRecord.OriginalFileName, fileRecord.ContentType);
    }

    public OperationResult ShareFile(UserAccount owner, Guid fileId, string targetUsername, bool canEdit)
    {
        if (!_store.Files.TryGetValue(fileId, out var fileRecord))
        {
            return new OperationResult(false, "File not found.");
        }

        if (fileRecord.OwnerUserId != owner.Id)
        {
            return new OperationResult(false, "Only the owner can share this file.");
        }

        var targetUser = _store.FindUserByUsername(targetUsername.Trim());
        if (targetUser is null)
        {
            return new OperationResult(false, "Target user does not exist.");
        }

        if (targetUser.Id == owner.Id)
        {
            return new OperationResult(false, "You already own this file.");
        }

        _store.AddOrUpdateShare(new FileShareRecord
        {
            FileId = fileRecord.Id,
            SharedWithUserId = targetUser.Id,
            CanEdit = canEdit,
            SharedAt = DateTimeOffset.UtcNow
        });

        return new OperationResult(true);
    }

    private bool CanRead(UserAccount requester, StoredFileRecord fileRecord)
    {
        return fileRecord.OwnerUserId == requester.Id || _store.FindShare(fileRecord.Id, requester.Id) is not null;
    }

    private bool CanEdit(UserAccount requester, StoredFileRecord fileRecord)
    {
        if (fileRecord.OwnerUserId == requester.Id)
        {
            return true;
        }

        return _store.FindShare(fileRecord.Id, requester.Id)?.CanEdit == true;
    }

    private FileSummary ToSummary(StoredFileRecord fileRecord, bool canEdit)
    {
        var ownerName = _store.Users.TryGetValue(fileRecord.OwnerUserId, out var owner)
            ? owner.Username
            : "Unknown";

        return new FileSummary(
            fileRecord.Id,
            fileRecord.OriginalFileName,
            ownerName,
            fileRecord.SizeInBytes,
            fileRecord.ContentType,
            fileRecord.UploadedAt,
            canEdit);
    }
}
