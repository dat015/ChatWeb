using System.Security.Claims;
using System.Threading.RateLimiting;
using ChatWeb.Api.Common;
using ChatWeb.Domain.Common;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ChatWeb.Api.Hubs;

/// <summary>
/// SignalR mặc định map user theo ClaimTypes.NameIdentifier; token của ta dùng claim "sub".
/// </summary>
internal sealed class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
}

/// <summary>
/// Hub filter (giống middleware nhưng cho từng lời gọi hub): giới hạn mỗi user tối đa
/// 30 lời gọi / 10 giây. Chống spam tin nhắn làm nghẽn server và làm phiền người nhận.
/// Rate limiter của HTTP không áp dụng được ở đây vì mọi lời gọi đi chung 1 kết nối WebSocket.
/// </summary>
internal sealed class HubRateLimitFilter : IHubFilter, IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter =
        PartitionedRateLimiter.Create<string, string>(userId => RateLimitPartition.GetSlidingWindowLimiter(
            userId,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromSeconds(10),
                SegmentsPerWindow = 5,
                QueueLimit = 0,
            }));

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var userId = invocationContext.Context.UserIdentifier ?? invocationContext.Context.ConnectionId;
        using var lease = _limiter.AttemptAcquire(userId);
        if (!lease.IsAcquired)
        {
            throw new HubException("Bạn thao tác quá nhanh, vui lòng thử lại sau giây lát.");
        }

        return await next(invocationContext);
    }

    public void Dispose() => _limiter.Dispose();
}

/// <summary>
/// Lỗi bất ngờ trong hub: ghi log ở server, client chỉ nhận thông báo chung.
/// DomainException (vi phạm quy tắc nghiệp vụ) thì trả nguyên message.
/// </summary>
internal sealed class HubExceptionFilter(ILogger<HubExceptionFilter> logger) : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(invocationContext);
        }
        catch (HubException)
        {
            throw;
        }
        catch (DomainException ex)
        {
            throw new HubException(ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Lỗi khi xử lý hub method {Method}", invocationContext.HubMethodName);
            throw new HubException("Đã có lỗi xảy ra, vui lòng thử lại.");
        }
    }
}
