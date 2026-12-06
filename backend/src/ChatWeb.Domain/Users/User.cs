using ChatWeb.Domain.Common;

namespace ChatWeb.Domain.Users;

public sealed class User
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 32;
    public const string UsernamePattern = "^[A-Za-z0-9_.]{3,32}$";
    public const int EmailMaxLength = 254;
    public const int DisplayNameMaxLength = 100;

    private User() { } // EF Core

    public Guid Id { get; private set; }
    public string Username { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? AvatarUrl { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset? LastSeenAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Factory method: cách duy nhất để tạo User hợp lệ.</summary>
    public static User Register(string username, string email, string passwordHash, string displayName, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash là bắt buộc.");
        }

        return new User
        {
            Id = Guid.CreateVersion7(now),
            Username = username.Trim(),
            Email = email.Trim(),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void ChangePasswordHash(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        UpdatedAt = now;
    }

    public void MarkSeen(DateTimeOffset now) => LastSeenAt = now;
}
