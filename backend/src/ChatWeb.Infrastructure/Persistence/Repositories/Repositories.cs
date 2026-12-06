using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Domain.Conversations;
using ChatWeb.Domain.Messages;
using ChatWeb.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatWeb.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> FindByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.Username == usernameOrEmail || u.Email == usernameOrEmail, ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Username == username, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Email == email, ct);

    public Task<bool> ExistsActiveAsync(Guid id, CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Id == id && u.IsActive, ct);

    public void Add(User user) => db.Users.Add(user);
}

internal sealed class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    /// <summary>Một câu UPDATE duy nhất, không load từng token lên bộ nhớ.</summary>
    public Task RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);
}

internal sealed class ConversationRepository(AppDbContext db) : IConversationRepository
{
    public Task<Conversation?> FindWithMembersAsync(Guid id, CancellationToken ct) =>
        db.Conversations.Include(c => c.Members).FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Guid?> FindIdByDirectKeyAsync(string directKey, CancellationToken ct) =>
        db.Conversations
            .Where(c => c.DirectKey == directKey)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(ct);

    public Task<ConversationMember?> FindMemberAsync(Guid conversationId, Guid userId, CancellationToken ct) =>
        db.ConversationMembers.FirstOrDefaultAsync(m => m.ConversationId == conversationId && m.UserId == userId, ct);

    public Task<bool> IsMemberAsync(Guid conversationId, Guid userId, CancellationToken ct) =>
        db.ConversationMembers.AnyAsync(m => m.ConversationId == conversationId && m.UserId == userId, ct);

    public async Task<IReadOnlyList<Guid>> GetMemberIdsAsync(Guid conversationId, CancellationToken ct) =>
        await db.ConversationMembers
            .Where(m => m.ConversationId == conversationId)
            .Select(m => m.UserId)
            .ToListAsync(ct);

    public void Add(Conversation conversation) => db.Conversations.Add(conversation);
}

internal sealed class MessageRepository(AppDbContext db) : IMessageRepository
{
    public Task<Message?> FindByIdAsync(long id, CancellationToken ct) =>
        db.Messages.FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<long?> GetLatestIdAsync(Guid conversationId, CancellationToken ct) =>
        db.Messages
            .Where(m => m.ConversationId == conversationId)
            .MaxAsync(m => (long?)m.Id, ct);

    public void Add(Message message) => db.Messages.Add(message);
}
