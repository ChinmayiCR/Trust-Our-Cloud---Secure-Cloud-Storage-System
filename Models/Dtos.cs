namespace SecureCloudStorage.Models;

public sealed record RegisterRequest(string Username, string Password);
public sealed record LoginRequest(string Username, string Password);
public sealed record AuthResponse(string Token, string Username);
public sealed record ShareFileRequest(string Username, bool CanEdit);

public sealed record FileSummary(
    Guid Id,
    string FileName,
    string OwnerUsername,
    long SizeInBytes,
    string ContentType,
    DateTimeOffset UploadedAt,
    bool CanEdit);

public sealed record UploadResult(
    Guid Id,
    string FileName,
    string OwnerUsername,
    long SizeInBytes,
    string ContentType,
    DateTimeOffset UploadedAt);

public sealed record DownloadResult(
    byte[] Content,
    string FileName,
    string ContentType);

public sealed record OperationResult(bool Success, string? Error = null);
public sealed record AuthResult(bool Success, UserAccount? User = null, string? Token = null, string? Error = null);
