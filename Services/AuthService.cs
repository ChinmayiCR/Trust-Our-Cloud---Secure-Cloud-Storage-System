using System.Security.Cryptography;
using SecureCloudStorage.Models;

namespace SecureCloudStorage.Services;

public sealed class AuthService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    private readonly InMemoryStore _store;
    private readonly PasswordService _passwordService;

    public AuthService(InMemoryStore store, PasswordService passwordService)
    {
        _store = store;
        _passwordService = passwordService;
    }

    public AuthResult Register(string username, string password)
    {
        username = username.Trim();
        if (_store.FindUserByUsername(username) is not null)
        {
            return new AuthResult(false, Error: "That username already exists.");
        }

        var (hash, salt) = _passwordService.HashPassword(password);
        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAt = DateTimeOffset.UtcNow
        };

        if (!_store.Users.TryAdd(user.Id, user))
        {
            return new AuthResult(false, Error: "Unable to create the user right now.");
        }

        return CreateSession(user);
    }

    public AuthResult Login(string username, string password)
    {
        var user = _store.FindUserByUsername(username.Trim());
        if (user is null || !_passwordService.VerifyPassword(password, user.PasswordHash, user.PasswordSalt))
        {
            return new AuthResult(false, Error: "Invalid username or password.");
        }

        return CreateSession(user);
    }

    public UserAccount? ValidateToken(string token)
    {
        if (!_store.Sessions.TryGetValue(token, out var session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _store.Sessions.TryRemove(token, out _);
            return null;
        }

        _store.Users.TryGetValue(session.UserId, out var user);
        return user;
    }

    private AuthResult CreateSession(UserAccount user)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        _store.AddOrUpdateSession(new SessionRecord
        {
            Token = token,
            UserId = user.Id,
            ExpiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime)
        });

        return new AuthResult(true, user, token);
    }
}
