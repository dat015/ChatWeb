using System.Security.Claims;
using ChatWeb.Api.Common;
using ChatWeb.Application.Conversations;
using ChatWeb.Application.Messages;
using ChatWeb.Application.Users;

namespace ChatWeb.Api.Endpoints;

/// <summary>
/// Endpoint chỉ làm 3 việc: nhận request → gọi use-case → đổi Result thành HTTP response.
/// Không chứa logic nghiệp vụ.
/// </summary>
public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users").WithTags("Users").RequireAuthorization();
        users.MapGet("/me", GetCurrentUserAsync);
        users.MapGet("/search", SearchUsersAsync);

        var conversations = app.MapGroup("/api/conversations").WithTags("Conversations").RequireAuthorization();
        conversations.MapGet("/", GetConversationsAsync);
        conversations.MapPost("/direct", OpenDirectConversationAsync);
        conversations.MapGet("/{conversationId:guid}/messages", GetMessagesAsync);
        conversations.MapPost("/{conversationId:guid}/read", MarkReadAsync);

        var messages = app.MapGroup("/api/messages").WithTags("Messages").RequireAuthorization();
        messages.MapDelete("/{messageId:long}", DeleteMessageAsync);

        return app;
    }

    private static async Task<IResult> GetCurrentUserAsync(ClaimsPrincipal user, UserService service, CancellationToken ct) =>
        (await service.GetCurrentAsync(user.GetUserId(), ct)).ToHttpResult();

    private static async Task<IResult> SearchUsersAsync(string? q, ClaimsPrincipal user, UserService service, CancellationToken ct) =>
        Results.Ok(await service.SearchAsync(user.GetUserId(), q, ct));

    private static async Task<IResult> GetConversationsAsync(ClaimsPrincipal user, ConversationService service, CancellationToken ct) =>
        Results.Ok(await service.GetMineAsync(user.GetUserId(), ct));

    private static async Task<IResult> OpenDirectConversationAsync(
        OpenDirectConversationRequest request, ClaimsPrincipal user, ConversationService service, CancellationToken ct) =>
        (await service.OpenDirectAsync(user.GetUserId(), request.UserId, ct)).ToHttpResult();

    private static async Task<IResult> GetMessagesAsync(
        Guid conversationId, long? before, int? limit, ClaimsPrincipal user, MessageService service, CancellationToken ct) =>
        (await service.GetHistoryAsync(user.GetUserId(), conversationId, before, limit, ct)).ToHttpResult();

    private static async Task<IResult> MarkReadAsync(
        Guid conversationId, ClaimsPrincipal user, ConversationService service, CancellationToken ct) =>
        (await service.MarkReadAsync(user.GetUserId(), conversationId, ct)).ToHttpResult();

    private static async Task<IResult> DeleteMessageAsync(
        long messageId, ClaimsPrincipal user, MessageService service, CancellationToken ct) =>
        (await service.DeleteAsync(user.GetUserId(), messageId, ct)).ToHttpResult();
}
