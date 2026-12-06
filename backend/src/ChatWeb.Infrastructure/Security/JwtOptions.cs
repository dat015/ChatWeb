using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ChatWeb.Infrastructure.Security;

/// <summary>
/// Options pattern: cấu hình có kiểu, được kiểm tra ngay lúc khởi động (ValidateOnStart).
/// Thiếu key hay key quá ngắn => app không chạy, thay vì chạy rồi lỗi lúc người dùng đăng nhập.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Bí mật ký token. Lấy từ user-secrets / biến môi trường, KHÔNG commit vào git.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
