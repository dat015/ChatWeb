using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Abstractions.Realtime;

namespace ChatWeb.Application.Presence;

/// <summary>
/// Trạng thái online. Một người có thể mở nhiều tab/thiết bị: chỉ báo "online" ở connection đầu tiên
/// và "offline" khi connection cuối cùng đóng, tránh nhấp nháy khi đóng 1 trong nhiều tab.
/// </summary>
public sealed class PresenceService(
    IPresenceTracker tracker,
    IUserRepository users,
    IChatQueries queries,
    IUnitOfWork unitOfWork,
    IChatNotifier notifier,
    TimeProvider time)
{
    public async Task UserConnectedAsync(Guid userId, string connectionId, CancellationToken ct)
    {
        if (tracker.TrackConnected(userId, connectionId))
        {
            await BroadcastAsync(new PresenceChangedEvent(userId, IsOnline: true, LastSeenAt: null), ct);
        }
    }

    public async Task UserDisconnectedAsync(Guid userId, string connectionId, CancellationToken ct)
    {
        if (!tracker.TrackDisconnected(userId, connectionId))
        {
            return;
        }

        var now = time.GetUtcNow();
        var user = await users.FindByIdAsync(userId, ct);
        if (user is not null)
        {
            user.MarkSeen(now);
            await unitOfWork.SaveChangesAsync(ct);
        }

        await BroadcastAsync(new PresenceChangedEvent(userId, IsOnline: false, LastSeenAt: now), ct);
    }

    /// <summary>Chỉ báo cho người có chung cuộc trò chuyện, không broadcast cho toàn hệ thống.</summary>
    private async Task BroadcastAsync(PresenceChangedEvent presenceEvent, CancellationToken ct)
    {
        var contactIds = await queries.GetContactIdsAsync(presenceEvent.UserId, ct);
        await notifier.PresenceChangedAsync(contactIds, presenceEvent);
    }
}
