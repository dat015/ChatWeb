using ChatWeb.Api.Common;
using ChatWeb.Application.Auth;
using ChatWeb.Application.Users;

namespace ChatWeb.Api.Endpoints;

public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, CurrentUserDto User);

/// <summary>
/// Refresh token nằm trong cookie HttpOnly: JavaScript (và mã độc XSS) không đọc được.
/// Access token chỉ trả trong body, frontend giữ trong bộ nhớ (không lưu localStorage).
/// </summary>
public static class AuthEndpoints
{
    private const string RefreshCookieName = "chatweb_rt";
    private const string RefreshCookiePath = "/api/auth";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync).RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/login", LoginAsync).RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/refresh", RefreshAsync).RequireRateLimiting(RateLimitPolicies.Refresh);
        group.MapPost("/logout", LogoutAsync);

        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request, AuthService auth, HttpContext http, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, http.GetClientInfo(), ct);
        return result.IsSuccess ? SignIn(http, result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, AuthService auth, HttpContext http, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, http.GetClientInfo(), ct);
        return result.IsSuccess ? SignIn(http, result.Value) : result.Error.ToProblem();
    }

    private static async Task<IResult> RefreshAsync(AuthService auth, HttpContext http, CancellationToken ct)
    {
        var result = await auth.RefreshAsync(http.Request.Cookies[RefreshCookieName], http.GetClientInfo(), ct);
        if (result.IsSuccess)
        {
            return SignIn(http, result.Value);
        }

        DeleteRefreshCookie(http);
        return result.Error.ToProblem();
    }

    private static async Task<IResult> LogoutAsync(AuthService auth, HttpContext http, CancellationToken ct)
    {
        await auth.LogoutAsync(http.Request.Cookies[RefreshCookieName], ct);
        DeleteRefreshCookie(http);
        return Results.NoContent();
    }

    private static IResult SignIn(HttpContext http, AuthResult auth)
    {
        http.Response.Cookies.Append(RefreshCookieName, auth.RefreshToken, CreateCookieOptions(http, auth.RefreshTokenExpiresAt));
        return Results.Ok(new AuthResponse(auth.AccessToken, auth.AccessTokenExpiresAt, auth.User));
    }

    private static void DeleteRefreshCookie(HttpContext http) =>
        http.Response.Cookies.Delete(RefreshCookieName, CreateCookieOptions(http, expiresAt: null));

    private static CookieOptions CreateCookieOptions(HttpContext http, DateTimeOffset? expiresAt) => new()
    {
        HttpOnly = true,
        // Strict: trình duyệt không gửi cookie khi request xuất phát từ site khác => chống CSRF.
        SameSite = SameSiteMode.Strict,
        Secure = http.Request.IsHttps,
        // Cookie chỉ được gửi kèm các request /api/auth/*, không đi theo mọi request.
        Path = RefreshCookiePath,
        Expires = expiresAt,
    };
}
