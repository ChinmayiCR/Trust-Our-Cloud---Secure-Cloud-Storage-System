namespace SecureCloudStorage.Models;

public sealed class SessionRecord
{
    public required string Token { get; init; }
    public Guid UserId { get; init; }
    public DateTimeOffset ExpiresAt { get; init; }
}
