namespace SecureCloudStorage.Models;

public sealed class UserAccount
{
    public Guid Id { get; init; }
    public required string Username { get; init; }
    public required byte[] PasswordHash { get; init; }
    public required byte[] PasswordSalt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
