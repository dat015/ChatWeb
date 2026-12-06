using ChatWeb.Domain.Common;

namespace ChatWeb.Domain.Conversations;

/// <summary>
/// Aggregate root: cuộc trò chuyện cùng danh sách thành viên.
/// Mọi thay đổi về thành viên đều đi qua class này để giữ đúng quy tắc.
/// </summary>
public sealed class Conversation
{
    public const int NameMaxLength = 100;
    public const int DirectKeyMaxLength = 80;

    private readonly List<ConversationMember> _members = [];

    private Conversation() { } // EF Core

    public Guid Id { get; private set; }
    public ConversationType Type { get; private set; }
    public string? Name { get; private set; }

    /// <summary>"idNhỏ:idLớn" – UNIQUE trong DB để 2 người chỉ có đúng 1 cuộc chat 1-1.</summary>
    public string? DirectKey { get; private set; }

    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? LastMessageAt { get; private set; }

    public IReadOnlyCollection<ConversationMember> Members => _members.AsReadOnly();

    public static Conversation CreateDirect(Guid initiatorId, Guid otherUserId, DateTimeOffset now)
    {
        if (initiatorId == otherUserId)
        {
            throw new DomainException("Không thể tạo cuộc trò chuyện với chính mình.");
        }

        var conversation = new Conversation
        {
            Id = Guid.CreateVersion7(now),
            Type = ConversationType.Direct,
            DirectKey = BuildDirectKey(initiatorId, otherUserId),
            CreatedBy = initiatorId,
            CreatedAt = now,
        };

        conversation._members.Add(ConversationMember.Create(conversation.Id, initiatorId, MemberRole.Member, now));
        conversation._members.Add(ConversationMember.Create(conversation.Id, otherUserId, MemberRole.Member, now));
        return conversation;
    }

    /// <summary>Không phụ thuộc thứ tự: (A,B) và (B,A) cho cùng một key.</summary>
    public static string BuildDirectKey(Guid userA, Guid userB)
    {
        var (first, second) = userA.CompareTo(userB) < 0 ? (userA, userB) : (userB, userA);
        return $"{first:N}:{second:N}";
    }

    public bool HasMember(Guid userId) => _members.Exists(m => m.UserId == userId);

    public IReadOnlyList<Guid> GetMemberIds() => _members.Select(m => m.UserId).ToArray();

    /// <summary>Chỉ tiến lên, không lùi: an toàn khi nhiều tin nhắn tới gần như cùng lúc.</summary>
    public void RecordMessage(DateTimeOffset sentAt)
    {
        if (LastMessageAt is null || sentAt > LastMessageAt)
        {
            LastMessageAt = sentAt;
        }
    }
}
