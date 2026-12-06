using System.Net;
using ChatWeb.Application.Users;
using ChatWeb.Domain.Common;
using ChatWeb.Domain.Users;
using FluentValidation;

namespace ChatWeb.Application.Auth;

public sealed record RegisterRequest(string Username, string Email, string Password, string DisplayName);

public sealed record LoginRequest(string UsernameOrEmail, string Password);

/// <summary>Thông tin thiết bị đăng nhập, lưu kèm refresh token để quản lý phiên.</summary>
public sealed record ClientInfo(IPAddress? IpAddress, string? UserAgent);

public sealed record AuthResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    CurrentUserDto User);

public static class AuthErrors
{
    public static readonly Error UsernameTaken =
        Error.Conflict("auth.username_taken", "Tên đăng nhập đã được sử dụng.");

    public static readonly Error EmailTaken =
        Error.Conflict("auth.email_taken", "Email đã được sử dụng.");

    public static readonly Error UsernameOrEmailTaken =
        Error.Conflict("auth.account_exists", "Tên đăng nhập hoặc email đã được sử dụng.");

    // Không nói rõ sai username hay sai mật khẩu: tránh lộ thông tin tài khoản nào tồn tại.
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Tên đăng nhập hoặc mật khẩu không đúng.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("auth.invalid_refresh_token", "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.");
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Vui lòng nhập tên đăng nhập.")
            .Matches(User.UsernamePattern)
            .WithMessage($"Tên đăng nhập gồm {User.UsernameMinLength}-{User.UsernameMaxLength} ký tự: chữ không dấu, số, dấu _ hoặc dấu chấm.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Vui lòng nhập email.")
            .MaximumLength(User.EmailMaxLength)
            .EmailAddress().WithMessage("Email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.")
            .MinimumLength(8).WithMessage("Mật khẩu tối thiểu 8 ký tự.")
            .MaximumLength(128).WithMessage("Mật khẩu tối đa 128 ký tự.")
            .Matches("[A-Za-z]").WithMessage("Mật khẩu phải có ít nhất 1 chữ cái.")
            .Matches("[0-9]").WithMessage("Mật khẩu phải có ít nhất 1 chữ số.");

        RuleFor(x => x.DisplayName)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Vui lòng nhập tên hiển thị.")
            .MaximumLength(User.DisplayNameMaxLength).WithMessage($"Tên hiển thị tối đa {User.DisplayNameMaxLength} ký tự.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UsernameOrEmail).NotEmpty().WithMessage("Vui lòng nhập tên đăng nhập hoặc email.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Vui lòng nhập mật khẩu.");
    }
}
