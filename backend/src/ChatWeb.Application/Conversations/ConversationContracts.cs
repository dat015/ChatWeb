using ChatWeb.Application.Messages;
using ChatWeb.Application.Users;
using ChatWeb.Domain.Common;
using ChatWeb.Domain.Conversations;

namespace ChatWeb.Application.Conversations;

/// <summary>Dữ liệu thô lấy từ DB (phía đọc), chưa gắn trạng thái online và tiêu đề hiển thị.</summary>
public sealed record ConversationReadModel(
    Guid Id,
    ConversationType Type,
    string? Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastMessageAt,
    IReadOnlyList<UserSummaryDto> Members,
    MessageDto? LastMessage,
    int UnreadCount);

public sealed record ConversationDto(
    Guid Id,
    ConversationType Type,
    string Title,
    IReadOnlyList<UserSummaryDto> Members,
    MessageDto? LastMessage,
    int UnreadCount,
    DateTimeOffset LastActivityAt);

public sealed record OpenDirectConversationRequest(Guid UserId);

public static class ConversationErrors
{
    // Người ngoài hỏi về cuộc trò chuyện họ không tham gia => trả NotFound (không phải Forbidden)
    // để không tiết lộ cuộc trò chuyện đó có tồn tại hay không.
    public static readonly Error NotFound =
        Error.NotFound("conversation.not_found", "Không tìm thấy cuộc trò chuyện.");

    public static readonly Error CannotChatWithSelf =
        Error.Validation("conversation.self_chat", "Không thể tạo cuộc trò chuyện với chính mình.");
}
