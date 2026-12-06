using System.Net;

namespace ChatWeb.Domain.Users;

/// <summary>
/// Một phiên đăng nhập. Chỉ lưu hash của token: lộ DB cũng không dùng được token.
/// Mỗi lần refresh, token cũ bị thu hồi và trỏ tới token mới (token rotation).
/// </summary>
public sealed class RefreshToken
{
    public const int UserAgentMaxLength = 512;

    private RefreshToken() { } // EF Core

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IPAddress? CreatedByIp { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ReplacedById { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    public static RefreshToken Issue(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset now,
        IPAddress? ip,
        string? userAgent) =>
        new()
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedAt = now,
            CreatedByIp = ip,
            UserAgent = userAgent is { Length: > UserAgentMaxLength } ? userAgent[..UserAgentMaxLength] : userAgent,
        };

    public bool IsActive(DateTimeOffset now) => !IsRevoked && now < ExpiresAt;

    /// <summary>
    /// Token vừa bị thay thế (rotation) trong khoảng thời gian ngắn: thường là do 2 request
    /// refresh chạy song song, không phải bị đánh cắp.
    /// </summary>
    public bool WasRotatedWithin(TimeSpan window, DateTimeOffset now) =>
        ReplacedById is not null && RevokedAt is { } revokedAt && now - revokedAt <= window;

    public void Revoke(DateTimeOffset now, Guid? replacedById = null)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAt = now;
        ReplacedById = replacedById;
    }
}
