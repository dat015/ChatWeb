using ChatWeb.Application.Messages;

namespace ChatWeb.Application.Abstractions.Realtime;

public sealed record TypingEvent(Guid ConversationId, Guid UserId);

public sealed record MessageDeletedEvent(Guid ConversationId, long MessageId);

public sealed record PresenceChangedEvent(Guid UserId, bool IsOnline, DateTimeOffset? LastSeenAt);

/// <summary>
/// Cổng (port) đẩy sự kiện realtime tới client. Application không biết SignalR tồn tại:
/// đổi sang WebSocket thuần hay Redis pub/sub chỉ cần viết implementation khác.
/// Implementation KHÔNG được ném lỗi: dữ liệu đã lưu thì request phải thành công,
/// client bị lỡ sự kiện sẽ tự đồng bộ lại khi reconnect.
/// </summary>
public interface IChatNotifier
{
    Task MessageCreatedAsync(IEnumerable<Guid> recipientIds, MessageDto message);

    Task MessageDeletedAsync(IEnumerable<Guid> recipientIds, MessageDeletedEvent deleted);

    Task UserTypingAsync(IEnumerable<Guid> recipientIds, TypingEvent typing);

    Task PresenceChangedAsync(IEnumerable<Guid> recipientIds, PresenceChangedEvent presence);
}

/// <summary>Theo dõi ai đang online (1 user có thể mở nhiều tab/thiết bị = nhiều connection).</summary>
public interface IPresenceTracker
{
    /// <returns>true nếu đây là connection đầu tiên của user (vừa chuyển sang online).</returns>
    bool TrackConnected(Guid userId, string connectionId);

    /// <returns>true nếu đây là connection cuối cùng của user (vừa chuyển sang offline).</returns>
    bool TrackDisconnected(Guid userId, string connectionId);

    bool IsOnline(Guid userId);
}
