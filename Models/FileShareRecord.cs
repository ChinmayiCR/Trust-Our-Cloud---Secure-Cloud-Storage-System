namespace SecureCloudStorage.Models;

public sealed class FileShareRecord
{
    public Guid FileId { get; init; }
    public Guid SharedWithUserId { get; init; }
    public bool CanEdit { get; init; }
    public DateTimeOffset SharedAt { get; init; }
}
