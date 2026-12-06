using ChatWeb.Application.Abstractions.Security;
using Microsoft.AspNetCore.Identity;

namespace ChatWeb.Infrastructure.Security;

/// <summary>
/// Adapter pattern: bọc PasswordHasher của ASP.NET Core Identity (PBKDF2-SHA512, salt ngẫu nhiên,
/// 100.000 vòng lặp) vào interface của Application. Không tự viết thuật toán hash mật khẩu.
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    // Hasher mặc định không dùng tới đối tượng user, nên truyền một object rỗng.
    private static readonly object HashSubject = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(HashSubject, password);

    public PasswordCheck Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(HashSubject, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed,
        };
}
