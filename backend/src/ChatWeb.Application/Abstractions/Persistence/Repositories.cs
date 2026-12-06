using ChatWeb.Domain.Conversations;
using ChatWeb.Domain.Messages;
using ChatWeb.Domain.Users;

namespace ChatWeb.Application.Abstractions.Persistence;

// Repository pattern (phía GHI): Application chỉ biết các interface này,
// không biết EF Core hay PostgreSQL. Mỗi method có tên theo đúng nhu cầu nghiệp vụ
// (không phải generic repository kiểu GetAll/Update cho mọi thứ).

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct);

    Task<User?> FindByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct);

    Task<bool> UsernameExistsAsync(string username, CancellationToken ct);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    Task<bool> ExistsActiveAsync(Guid id, CancellationToken ct);

    void Add(User user);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct);

    Task RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct);

    void Add(RefreshToken token);
}

public interface IConversationRepository
{
    Task<Conversation?> FindWithMembersAsync(Guid id, CancellationToken ct);

    Task<Guid?> FindIdByDirectKeyAsync(string directKey, CancellationToken ct);

    Task<ConversationMember?> FindMemberAsync(Guid conversationId, Guid userId, CancellationToken ct);

    Task<bool> IsMemberAsync(Guid conversationId, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<Guid>> GetMemberIdsAsync(Guid conversationId, CancellationToken ct);

    void Add(Conversation conversation);
}

public interface IMessageRepository
{
    Task<Message?> FindByIdAsync(long id, CancellationToken ct);

    Task<long?> GetLatestIdAsync(Guid conversationId, CancellationToken ct);

    void Add(Message message);
}
