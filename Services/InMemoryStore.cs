using System.Collections.Concurrent;
using SecureCloudStorage.Models;

namespace SecureCloudStorage.Services;

public sealed class InMemoryStore
{
    public ConcurrentDictionary<Guid, UserAccount> Users { get; } = new();
    public ConcurrentDictionary<Guid, StoredFileRecord> Files { get; } = new();
    public ConcurrentDictionary<string, SessionRecord> Sessions { get; } = new(StringComparer.Ordinal);
    public ConcurrentDictionary<string, FileShareRecord> Shares { get; } = new(StringComparer.Ordinal);

    public UserAccount? FindUserByUsername(string username)
    {
        return Users.Values.FirstOrDefault(user => string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase));
    }

    public void AddOrUpdateSession(SessionRecord session)
    {
        Sessions[session.Token] = session;
    }

    public FileShareRecord? FindShare(Guid fileId, Guid userId)
    {
        Shares.TryGetValue(GetShareKey(fileId, userId), out var share);
        return share;
    }

    public void AddOrUpdateShare(FileShareRecord share)
    {
        Shares[GetShareKey(share.FileId, share.SharedWithUserId)] = share;
    }

    public IEnumerable<FileShareRecord> GetSharesForUser(Guid userId)
    {
        return Shares.Values.Where(share => share.SharedWithUserId == userId);
    }

    private static string GetShareKey(Guid fileId, Guid userId) => $"{fileId}:{userId}";
}
