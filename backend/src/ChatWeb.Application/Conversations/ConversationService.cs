using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Application.Users;
using ChatWeb.Domain.Common;
using ChatWeb.Domain.Conversations;

namespace ChatWeb.Application.Conversations;

public sealed class ConversationService(
    IConversationRepository conversations,
    IMessageRepository messages,
    IUserRepository users,
    IChatQueries queries,
    IUnitOfWork unitOfWork,
    IChatNotifier notifier,
    IPresenceTracker presence,
    TimeProvider time)
{
    public async Task<IReadOnlyList<ConversationDto>> GetMineAsync(Guid userId, CancellationToken ct)
    {
        var rows = await queries.GetConversationsAsync(userId, conversationId: null, ct);
        return rows.Select(row => ToDto(row, userId)).ToList();
    }

    /// <summary>
    /// Mở (hoặc tạo nếu chưa có) cuộc chat 1-1. Idempotent: gọi bao nhiêu lần cũng ra cùng 1 cuộc chat.
    /// </summary>
    public async Task<Result<ConversationDto>> OpenDirectAsync(Guid userId, Guid otherUserId, CancellationToken ct)
    {
        if (userId == otherUserId)
        {
            return ConversationErrors.CannotChatWithSelf;
        }

        if (!await users.ExistsActiveAsync(otherUserId, ct))
        {
            return UserErrors.NotFound;
        }

        var directKey = Conversation.BuildDirectKey(userId, otherUserId);
        var conversationId = await conversations.FindIdByDirectKeyAsync(directKey, ct)
                             ?? await CreateDirectAsync(userId, otherUserId, directKey, ct);

        var rows = await queries.GetConversationsAsync(userId, conversationId, ct);
        return ToDto(rows.Single(), userId);
    }

    public async Task<Result> MarkReadAsync(Guid userId, Guid conversationId, CancellationToken ct)
    {
        var member = await conversations.FindMemberAsync(conversationId, userId, ct);
        if (member is null)
        {
            return ConversationErrors.NotFound;
        }

        var latestMessageId = await messages.GetLatestIdAsync(conversationId, ct);
        if (latestMessageId is { } latest)
        {
            member.MarkReadUpTo(latest);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return Result.Success();
    }

    public async Task<Result> NotifyTypingAsync(Guid userId, Guid conversationId, CancellationToken ct)
    {
        var memberIds = await conversations.GetMemberIdsAsync(conversationId, ct);
        if (!memberIds.Contains(userId))
        {
            return ConversationErrors.NotFound;
        }

        await notifier.UserTypingAsync(memberIds.Where(id => id != userId), new TypingEvent(conversationId, userId));
        return Result.Success();
    }

    private async Task<Guid> CreateDirectAsync(Guid userId, Guid otherUserId, string directKey, CancellationToken ct)
    {
        var conversation = Conversation.CreateDirect(userId, otherUserId, time.GetUtcNow());
        conversations.Add(conversation);

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return conversation.Id;
        }
        catch (UniqueConstraintViolationException)
        {
            // Race condition: hai người bấm "nhắn tin" cho nhau cùng lúc.
            // Người chậm hơn bị UNIQUE(direct_key) chặn => dùng luôn cuộc chat người kia vừa tạo.
            return await conversations.FindIdByDirectKeyAsync(directKey, ct)
                   ?? throw new InvalidOperationException("Không tìm thấy cuộc trò chuyện sau khi xung đột UNIQUE.");
        }
    }

    private ConversationDto ToDto(ConversationReadModel row, Guid currentUserId)
    {
        var members = row.Members
            .Select(m => m with { IsOnline = presence.IsOnline(m.Id) })
            .ToList();

        var title = row.Type == ConversationType.Direct
            ? members.FirstOrDefault(m => m.Id != currentUserId)?.DisplayName ?? "Người dùng"
            : row.Name ?? "Nhóm";

        return new ConversationDto(
            row.Id,
            row.Type,
            title,
            members,
            row.LastMessage,
            row.UnreadCount,
            row.LastMessageAt ?? row.CreatedAt);
    }
}
