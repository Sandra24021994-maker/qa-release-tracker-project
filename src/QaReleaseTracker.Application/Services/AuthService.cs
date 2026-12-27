using System.Security.Cryptography;
using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Application.Services;

public class AuthService
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;
    private readonly IQaRepository _repository;

    public AuthService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<AppUser?> ValidateCredentialsAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Username and password are required.");
        }

        var user = await _repository.GetUserByUsernameAsync(NormalizeUsername(username), cancellationToken);
        if (user is null)
        {
            return null;
        }

        var utcNow = DateTime.UtcNow;
        if (user.IsLockedOut(utcNow))
        {
            throw new ValidationException("Account is temporarily locked after too many failed sign-in attempts. Try again later.");
        }

        if (!VerifyPassword(password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.LockoutUntil = utcNow.Add(LockoutDuration);
                user.FailedLoginCount = 0;
            }

            await _repository.SaveChangesAsync(cancellationToken);
            return null;
        }

        user.FailedLoginCount = 0;
        user.LockoutUntil = null;
        await _repository.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<AppUser> RegisterAsync(
        string username,
        string displayName,
        string password,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(password))
        {
            throw new ValidationException("Username, display name, and password are required.");
        }

        var normalizedUsername = NormalizeUsername(username);
        if (normalizedUsername.Length is < 3 or > 80)
        {
            throw new ValidationException("Username must be between 3 and 80 characters.");
        }

        if (displayName.Trim().Length > 150)
        {
            throw new ValidationException("Display name cannot exceed 150 characters.");
        }

        if (!normalizedUsername.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '_' or '-'))
        {
            throw new ValidationException("Username can contain only letters, numbers, dots, underscores, and hyphens.");
        }

        if (password.Length < 8)
        {
            throw new ValidationException("Password must be at least 8 characters.");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new ValidationException("Password must contain at least one letter and one number.");
        }

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            throw new ValidationException("Password and confirmation do not match.");
        }

        var existing = await _repository.GetUserByUsernameAsync(normalizedUsername, cancellationToken);
        if (existing is not null)
        {
            throw new ValidationException("That username is already taken.");
        }

        var user = new AppUser
        {
            Username = normalizedUsername,
            DisplayName = displayName.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = HashPassword(password);

        _repository.AddUser(user);
        await _repository.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task EnsureSeedUsersAsync(CancellationToken cancellationToken = default)
    {
        if (await _repository.HasUsersAsync(cancellationToken))
        {
            return;
        }

        AddSeedUser("qa", "QA user", "Qa123!");
        AddSeedUser("admin", "Administrator", "Admin123!");
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private void AddSeedUser(string username, string displayName, string password)
    {
        var user = new AppUser
        {
            Username = username,
            DisplayName = displayName,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = HashPassword(password);
        _repository.AddUser(user);
    }

    private static string NormalizeUsername(string username) =>
        username.Trim().ToLowerInvariant();

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
