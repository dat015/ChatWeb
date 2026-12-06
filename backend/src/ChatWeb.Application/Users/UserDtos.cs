using ChatWeb.Domain.Users;

namespace ChatWeb.Application.Users;

/// <summary>Thông tin của chính mình (có email).</summary>
public sealed record CurrentUserDto(Guid Id, string Username, string Email, string DisplayName, string? AvatarUrl)
{
    public static CurrentUserDto From(User user) =>
        new(user.Id, user.Username, user.Email, user.DisplayName, user.AvatarUrl);
}

/// <summary>Thông tin công khai của người khác (không lộ email).</summary>
public sealed record UserSummaryDto(
    Guid Id,
    string Username,
    string DisplayName,
    string? AvatarUrl,
    bool IsOnline,
    DateTimeOffset? LastSeenAt);
