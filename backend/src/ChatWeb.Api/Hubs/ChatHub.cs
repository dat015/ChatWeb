using ChatWeb.Api.Common;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Application.Conversations;
using ChatWeb.Application.Messages;
using ChatWeb.Application.Presence;
using ChatWeb.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatWeb.Api.Hubs;

/// <summary>
/// Strongly-typed hub client: server gọi method của client qua interface,
/// gõ sai tên sự kiện sẽ báo lỗi lúc biên dịch thay vì im lặng không chạy.
/// </summary>
public interface IChatClient
{
    Task MessageReceived(MessageDto message);

    Task MessageDeleted(MessageDeletedEvent deleted);

    Task UserTyping(TypingEvent typing);

    Task PresenceChanged(PresenceChangedEvent presence);
}

/// <summary>
/// Hub mỏng giống endpoint: chỉ chuyển lời gọi sang use-case.
/// Gửi tới client bằng Clients.Users(userId) thay vì tự quản lý group: SignalR tự gom
/// mọi connection (nhiều tab, nhiều thiết bị) của cùng một user.
/// </summary>
[Authorize]
public sealed class ChatHub(
    MessageService messages,
    ConversationService conversations,
    PresenceService presence) : Hub<IChatClient>
{
    private Guid CurrentUserId => Context.User!.GetUserId();

    public override async Task OnConnectedAsync()
    {
        await presence.UserConnectedAsync(CurrentUserId, Context.ConnectionId, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Connection đã đóng nên ConnectionAborted đã bị hủy: dùng None để vẫn ghi được last_seen_at.
        await presence.UserDisconnectedAsync(CurrentUserId, Context.ConnectionId, CancellationToken.None);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Trả về tin đã lưu (có Id thật) làm "ack" cho client.</summary>
    public async Task<MessageDto> SendMessage(SendMessageRequest request)
    {
        var result = await messages.SendAsync(CurrentUserId, request, Context.ConnectionAborted);
        return result.IsSuccess ? result.Value : throw ToHubException(result.Error);
    }

    public async Task Typing(Guid conversationId)
    {
        var result = await conversations.NotifyTypingAsync(CurrentUserId, conversationId, Context.ConnectionAborted);
        if (result.IsFailure)
        {
            throw ToHubException(result.Error);
        }
    }

    /// <summary>
    /// Chỉ HubException mới được SignalR gửi nguyên message về client.
    /// Lỗi validation: trả lỗi cụ thể đầu tiên (vd "Tin nhắn không được để trống.") thay vì câu chung chung.
    /// </summary>
    private static HubException ToHubException(Error error) =>
        new(error.Details?.Values.SelectMany(messages => messages).FirstOrDefault() ?? error.Message);
}
