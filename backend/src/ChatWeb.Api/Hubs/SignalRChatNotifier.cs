using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Application.Messages;
using Microsoft.AspNetCore.SignalR;

namespace ChatWeb.Api.Hubs;

/// <summary>
/// Adapter: hiện thực IChatNotifier (của Application) bằng SignalR.
/// Lỗi gửi realtime chỉ ghi log, không làm hỏng request: tin nhắn đã lưu DB an toàn,
/// client lỡ sự kiện sẽ tải lại khi kết nối lại.
/// </summary>
internal sealed class SignalRChatNotifier(
    IHubContext<ChatHub, IChatClient> hub,
    ILogger<SignalRChatNotifier> logger) : IChatNotifier
{
    public Task MessageCreatedAsync(IEnumerable<Guid> recipientIds, MessageDto message) =>
        SendAsync(recipientIds, client => client.MessageReceived(message), nameof(IChatClient.MessageReceived));

    public Task MessageDeletedAsync(IEnumerable<Guid> recipientIds, MessageDeletedEvent deleted) =>
        SendAsync(recipientIds, client => client.MessageDeleted(deleted), nameof(IChatClient.MessageDeleted));

    public Task UserTypingAsync(IEnumerable<Guid> recipientIds, TypingEvent typing) =>
        SendAsync(recipientIds, client => client.UserTyping(typing), nameof(IChatClient.UserTyping));

    public Task PresenceChangedAsync(IEnumerable<Guid> recipientIds, PresenceChangedEvent presence) =>
        SendAsync(recipientIds, client => client.PresenceChanged(presence), nameof(IChatClient.PresenceChanged));

    private async Task SendAsync(IEnumerable<Guid> recipientIds, Func<IChatClient, Task> send, string eventName)
    {
        var userIds = recipientIds.Select(id => id.ToString()).ToArray();
        if (userIds.Length == 0)
        {
            return;
        }

        try
        {
            await send(hub.Clients.Users(userIds));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không gửi được sự kiện realtime {Event} tới {Count} người dùng", eventName, userIds.Length);
        }
    }
}
