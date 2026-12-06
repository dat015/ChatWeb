using System.Security.Claims;
using ChatWeb.Application.Auth;
using ChatWeb.Domain.Common;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ChatWeb.Api.Common;

public static class HttpExtensions
{
    /// <summary>Id người dùng lấy từ claim "sub" của JWT (đã được xác thực).</summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new InvalidOperationException("Token không chứa claim 'sub' hợp lệ.");

    public static ClientInfo GetClientInfo(this HttpContext http) =>
        new(http.Connection.RemoteIpAddress, http.Request.Headers.UserAgent.ToString());

    public static IResult ToHttpResult<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();

    /// <summary>Mọi lỗi trả về cùng một định dạng chuẩn RFC 9457 (ProblemDetails).</summary>
    public static IResult ToProblem(this Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Details is not null)
        {
            extensions["errors"] = error.Details;
        }

        return Results.Problem(statusCode: statusCode, title: error.Message, extensions: extensions);
    }
}
