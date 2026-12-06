using ChatWeb.Application.Abstractions.Realtime;

namespace ChatWeb.Infrastructure.Realtime;

/// <summary>
/// Lưu trong RAM (Singleton). Thread-safe vì nhiều connection connect/disconnect cùng lúc.
/// Giới hạn: chỉ đúng khi chạy 1 server. Chạy nhiều server thì thay bằng bản dùng Redis,
/// không phải sửa dòng nào ở Application nhờ interface IPresenceTracker.
/// </summary>
internal sealed class InMemoryPresenceTracker : IPresenceTracker
{
    private readonly Dictionary<Guid, HashSet<string>> _connectionsByUser = [];
    private readonly Lock _lock = new();

    public bool TrackConnected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByUser.TryGetValue(userId, out var connections))
            {
                connections = [];
                _connectionsByUser[userId] = connections;
            }

            connections.Add(connectionId);
            return connections.Count == 1;
        }
    }

    public bool TrackDisconnected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByUser.TryGetValue(userId, out var connections) || !connections.Remove(connectionId))
            {
                return false;
            }

            if (connections.Count > 0)
            {
                return false;
            }

            _connectionsByUser.Remove(userId);
            return true;
        }
    }

    public bool IsOnline(Guid userId)
    {
        lock (_lock)
        {
            return _connectionsByUser.ContainsKey(userId);
        }
    }
}
