using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Conversations;
using ChatWeb.Application.Messages;
using ChatWeb.Application.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatWeb.Infrastructure.Persistence.Queries;

/// <summary>
/// Phía đọc: AsNoTracking + Select thẳng ra DTO, để EF sinh SQL chỉ lấy đúng các cột cần.
/// </summary>
internal sealed class ChatQueries(AppDbContext db) : IChatQueries
{
    private const int MaxConversations = 100;

    public async Task<IReadOnlyList<ConversationReadModel>> GetConversationsAsync(
        Guid userId, Guid? conversationId, CancellationToken ct)
    {
        var query = db.Conversations.AsNoTracking()
            .Where(c => c.Members.Any(m => m.UserId == userId));

        if (conversationId is { } id)
        {
            query = query.Where(c => c.Id == id);
        }

        return await query
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .Take(MaxConversations)
            .Select(c => new ConversationReadModel(
                c.Id,
                c.Type,
                c.Name,
                c.CreatedAt,
                c.LastMessageAt,
                c.Members
                    .Join(db.Users, m => m.UserId, u => u.Id, (_, u) => new UserSummaryDto(
                        u.Id, u.Username, u.DisplayName, u.AvatarUrl, false, u.LastSeenAt))
                    .ToList(),
                db.Messages
                    .Where(m => m.ConversationId == c.Id)
                    .OrderByDescending(m => m.Id)
                    .Select(m => new MessageDto(
                        m.Id,
                        m.ConversationId,
                        m.SenderId,
                        m.Type,
                        m.DeletedAt == null ? m.Content : null,
                        m.DeletedAt != null,
                        m.CreatedAt))
                    .FirstOrDefault(),
                db.Messages.Count(m =>
                    m.ConversationId == c.Id
                    && m.SenderId != userId
                    && m.DeletedAt == null
                    && m.Id > (c.Members
                        .Where(x => x.UserId == userId)
                        .Select(x => x.LastReadMessageId)
                        .FirstOrDefault() ?? 0))))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid conversationId, long? beforeId, int limit, CancellationToken ct)
    {
        var query = db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId);

        // Keyset pagination: "WHERE id < @before" dùng index, nhanh như nhau dù ở trang 1 hay trang 1000
        // (OFFSET thì càng về sau càng chậm và dễ lệch khi có tin mới chen vào).
        if (beforeId is { } before)
        {
            query = query.Where(m => m.Id < before);
        }

        var newestFirst = await query
            .OrderByDescending(m => m.Id)
            .Take(limit)
            .Select(m => new MessageDto(
                m.Id,
                m.ConversationId,
                m.SenderId,
                m.Type,
                m.DeletedAt == null ? m.Content : null,
                m.DeletedAt != null,
                m.CreatedAt))
            .ToListAsync(ct);

        newestFirst.Reverse();
        return newestFirst;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> SearchUsersAsync(
        string term, Guid excludeUserId, int limit, CancellationToken ct)
    {
        var pattern = $"%{EscapeLikePattern(term)}%";

        return await db.Users.AsNoTracking()
            .Where(u => u.Id != excludeUserId && u.IsActive)
            .Where(u => EF.Functions.ILike(u.Username, pattern, @"\")
                        || EF.Functions.ILike(u.DisplayName, pattern, @"\"))
            .OrderBy(u => u.DisplayName)
            .Take(limit)
            .Select(u => new UserSummaryDto(u.Id, u.Username, u.DisplayName, u.AvatarUrl, false, u.LastSeenAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetContactIdsAsync(Guid userId, CancellationToken ct) =>
        await db.ConversationMembers.AsNoTracking()
            .Where(m => m.UserId != userId
                        && db.ConversationMembers.Any(mine => mine.UserId == userId && mine.ConversationId == m.ConversationId))
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(ct);

    /// <summary>Người dùng gõ "%" hay "_" thì tìm đúng ký tự đó, không phải wildcard.</summary>
    private static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
