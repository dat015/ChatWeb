using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Security;
using ChatWeb.Application.Common;
using ChatWeb.Application.Users;
using ChatWeb.Domain.Common;
using ChatWeb.Domain.Users;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace ChatWeb.Application.Auth;

/// <summary>
/// Use-case đăng ký / đăng nhập / làm mới phiên / đăng xuất.
/// Access token (JWT, sống ngắn) + refresh token (sống dài, xoay vòng mỗi lần dùng).
/// </summary>
public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    TimeProvider time,
    ILogger<AuthService> logger)
{
    /// <summary>
    /// Hai tab cùng refresh một lúc: tab chậm hơn gửi token vừa bị xoay vòng.
    /// Trong khoảng này coi là bình thường, không coi là token bị đánh cắp.
    /// </summary>
    private static readonly TimeSpan RotationGracePeriod = TimeSpan.FromSeconds(30);

    public async Task<Result<AuthResult>> RegisterAsync(RegisterRequest request, ClientInfo client, CancellationToken ct)
    {
        if (await registerValidator.ValidateToErrorAsync(request, ct) is { } validationError)
        {
            return validationError;
        }

        if (await users.UsernameExistsAsync(request.Username.Trim(), ct))
        {
            return AuthErrors.UsernameTaken;
        }

        if (await users.EmailExistsAsync(request.Email.Trim(), ct))
        {
            return AuthErrors.EmailTaken;
        }

        var now = time.GetUtcNow();
        var user = User.Register(request.Username, request.Email, passwordHasher.Hash(request.Password), request.DisplayName, now);
        users.Add(user);
        var session = StartSession(user, client, now);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (UniqueConstraintViolationException)
        {
            // Hai người đăng ký cùng username/email cùng lúc: cả hai đều qua bước kiểm tra ở trên,
            // ràng buộc UNIQUE trong DB chặn người thứ hai.
            return AuthErrors.UsernameOrEmailTaken;
        }

        logger.LogInformation("User {UserId} đã đăng ký", user.Id);
        return session;
    }

    public async Task<Result<AuthResult>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken ct)
    {
        if (await loginValidator.ValidateToErrorAsync(request, ct) is { } validationError)
        {
            return validationError;
        }

        var user = await users.FindByUsernameOrEmailAsync(request.UsernameOrEmail.Trim(), ct);
        if (user is null || !user.IsActive)
        {
            return AuthErrors.InvalidCredentials;
        }

        var check = passwordHasher.Verify(user.PasswordHash, request.Password);
        if (check == PasswordCheck.Failed)
        {
            logger.LogInformation("Đăng nhập thất bại cho user {UserId}", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        var now = time.GetUtcNow();
        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.ChangePasswordHash(passwordHasher.Hash(request.Password), now);
        }

        var session = StartSession(user, client, now);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    public async Task<Result<AuthResult>> RefreshAsync(string? rawRefreshToken, ClientInfo client, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var stored = await refreshTokens.FindByHashAsync(tokenService.HashRefreshToken(rawRefreshToken), ct);
        if (stored is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = time.GetUtcNow();
        if (stored.IsRevoked)
        {
            if (!stored.WasRotatedWithin(RotationGracePeriod, now))
            {
                // Token đã thu hồi từ lâu mà vẫn bị dùng lại => khả năng cao bị đánh cắp.
                // Thu hồi toàn bộ phiên của user: kẻ gian và chủ tài khoản đều phải đăng nhập lại.
                logger.LogWarning("Phát hiện dùng lại refresh token đã thu hồi của user {UserId}", stored.UserId);
                await refreshTokens.RevokeAllActiveAsync(stored.UserId, now, ct);
            }

            return AuthErrors.InvalidRefreshToken;
        }

        if (!stored.IsActive(now))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var user = await users.FindByIdAsync(stored.UserId, ct);
        if (user is null || !user.IsActive)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var session = StartSession(user, client, now, out var newToken);
        stored.Revoke(now, replacedById: newToken.Id);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    /// <summary>Idempotent: gọi nhiều lần hoặc với token không hợp lệ vẫn thành công.</summary>
    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var stored = await refreshTokens.FindByHashAsync(tokenService.HashRefreshToken(rawRefreshToken), ct);
        if (stored is null)
        {
            return;
        }

        stored.Revoke(time.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
    }

    private AuthResult StartSession(User user, ClientInfo client, DateTimeOffset now) =>
        StartSession(user, client, now, out _);

    /// <summary>Tạo cặp token mới. Chưa lưu DB: caller gọi SaveChanges để lưu cùng các thay đổi khác.</summary>
    private AuthResult StartSession(User user, ClientInfo client, DateTimeOffset now, out RefreshToken refreshToken)
    {
        var access = tokenService.CreateAccessToken(user);
        var refresh = tokenService.CreateRefreshToken();

        refreshToken = RefreshToken.Issue(user.Id, refresh.Hash, refresh.ExpiresAt, now, client.IpAddress, client.UserAgent);
        refreshTokens.Add(refreshToken);

        return new AuthResult(access.Token, access.ExpiresAt, refresh.RawToken, refresh.ExpiresAt, CurrentUserDto.From(user));
    }
}
