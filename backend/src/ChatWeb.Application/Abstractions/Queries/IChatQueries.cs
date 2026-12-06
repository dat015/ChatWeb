using ChatWeb.Application.Conversations;
using ChatWeb.Application.Messages;
using ChatWeb.Application.Users;

namespace ChatWeb.Application.Abstractions.Queries;

/// <summary>
/// CQRS-lite (phía ĐỌC): truy vấn trả thẳng DTO, không load entity, không tracking.
/// Màn hình danh sách chat cần join nhiều bảng + đếm chưa đọc: viết riêng sẽ nhanh và rõ hơn
/// so với load aggregate rồi map.
/// </summary>
public interface IChatQueries
{
    Task<IReadOnlyList<ConversationReadModel>> GetConversationsAsync(Guid userId, Guid? conversationId, CancellationToken ct);

    /// <summary>Trả về theo thứ tự cũ → mới. <paramref name="beforeId"/> = null nghĩa là trang mới nhất.</summary>
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(Guid conversationId, long? beforeId, int limit, CancellationToken ct);

    Task<IReadOnlyList<UserSummaryDto>> SearchUsersAsync(string term, Guid excludeUserId, int limit, CancellationToken ct);

    /// <summary>Những người có chung ít nhất 1 cuộc trò chuyện với user (để báo online/offline).</summary>
    Task<IReadOnlyList<Guid>> GetContactIdsAsync(Guid userId, CancellationToken ct);
}
