using ChatWeb.Domain.Common;

namespace ChatWeb.Domain.Messages;

public enum MessageType : short
{
    Text = 1,
    System = 9,
}

/// <summary>
/// Aggregate riêng (không nằm trong Conversation) vì số lượng tin nhắn rất lớn:
/// không bao giờ load toàn bộ tin nhắn chỉ để thêm 1 tin.
/// </summary>
public sealed class Message
{
    public const int MaxContentLength = 4000;

    private Message() { } // EF Core

    /// <summary>bigint tăng dần: dùng để sắp xếp và phân trang (keyset pagination).</summary>
    public long Id { get; private set; }

    public Guid ConversationId { get; private set; }

    /// <summary>Null với tin hệ thống hoặc khi tài khoản người gửi đã bị xóa.</summary>
    public Guid? SenderId { get; private set; }

    public MessageType Type { get; private set; }
    public string Content { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Xóa mềm (thu hồi): dữ liệu vẫn còn trong DB, có thể khôi phục.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    public static Message CreateText(Guid conversationId, Guid senderId, string content, DateTimeOffset now)
    {
        var text = content.Trim();
        if (text.Length is 0 or > MaxContentLength)
        {
            throw new DomainException($"Nội dung tin nhắn phải từ 1 đến {MaxContentLength} ký tự.");
        }

        return new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Type = MessageType.Text,
            Content = text,
            CreatedAt = now,
        };
    }

    public Result Delete(Guid requestedBy, DateTimeOffset now)
    {
        if (SenderId != requestedBy)
        {
            return MessageErrors.NotSender;
        }

        DeletedAt ??= now;
        return Result.Success();
    }
}
