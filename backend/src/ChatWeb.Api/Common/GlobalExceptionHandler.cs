using ChatWeb.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace ChatWeb.Api.Common;

/// <summary>
/// Chốt chặn cuối cho lỗi bất ngờ: ghi log đầy đủ ở server, trả cho client thông báo chung chung
/// (không lộ stack trace, câu SQL, tên bảng...).
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (statusCode, title) = exception switch
        {
            DomainException domain => (StatusCodes.Status400BadRequest, domain.Message),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "Request không hợp lệ."),
            _ => (StatusCodes.Status500InternalServerError, "Đã có lỗi xảy ra, vui lòng thử lại sau."),
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Lỗi chưa được xử lý tại {Method} {Path}", http.Request.Method, http.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Request không hợp lệ tại {Path}", http.Request.Path);
        }

        http.Response.StatusCode = statusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = { Status = statusCode, Title = title },
        });
    }
}
