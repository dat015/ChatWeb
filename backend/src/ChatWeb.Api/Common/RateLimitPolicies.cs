using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ChatWeb.Api.Common;

/// <summary>Giới hạn số request theo IP: chống dò mật khẩu (brute force) và spam đăng ký.</summary>
public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Refresh = "refresh";

    public static IServiceCollection AddRateLimitPolicies(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(Auth, http => RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(http),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));

            options.AddPolicy(Refresh, http => RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(http),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
        });

    private static string PartitionKey(HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
