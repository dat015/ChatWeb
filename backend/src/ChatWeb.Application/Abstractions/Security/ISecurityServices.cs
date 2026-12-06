using ChatWeb.Domain.Users;

namespace ChatWeb.Application.Abstractions.Security;

public enum PasswordCheck
{
    Failed,
    Success,

    /// <summary>Mật khẩu đúng nhưng hash dùng thuật toán/tham số cũ: nên hash lại.</summary>
    SuccessRehashNeeded,
}

public interface IPasswordHasher
{
    string Hash(string password);

    PasswordCheck Verify(string passwordHash, string password);
}

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>RawToken gửi cho client (cookie); Hash lưu vào DB.</summary>
public sealed record RefreshTokenValue(string RawToken, string Hash, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(User user);

    RefreshTokenValue CreateRefreshToken();

    string HashRefreshToken(string rawToken);
}
