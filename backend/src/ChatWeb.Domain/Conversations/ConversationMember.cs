namespace ChatWeb.Domain.Conversations;

public sealed class ConversationMember
{
    private ConversationMember() { } // EF Core

    public Guid ConversationId { get; private set; }
    public Guid UserId { get; private set; }
    public MemberRole Role { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>Tin nhắn cuối cùng đã đọc: số tin chưa đọc = số tin có Id lớn hơn giá trị này.</summary>
    public long? LastReadMessageId { get; private set; }

    internal static ConversationMember Create(Guid conversationId, Guid userId, MemberRole role, DateTimeOffset now) =>
        new()
        {
            ConversationId = conversationId,
            UserId = userId,
            Role = role,
            JoinedAt = now,
        };

    /// <summary>Không cho lùi mốc đã đọc (request cũ tới muộn không ghi đè request mới).</summary>
    public void MarkReadUpTo(long messageId)
    {
        if (LastReadMessageId is null || messageId > LastReadMessageId)
        {
            LastReadMessageId = messageId;
        }
    }
}
