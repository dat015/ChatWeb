using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Domain.Conversations;
using ChatWeb.Domain.Messages;
using ChatWeb.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ChatWeb.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    /// <summary>
    /// Dịch lỗi riêng của PostgreSQL (mã 23505) sang exception của tầng Application,
    /// để Application xử lý race condition mà không phụ thuộc Npgsql.
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            // Bỏ các entity lỗi khỏi bộ nhớ để lần SaveChanges sau trong cùng request không thử insert lại.
            ChangeTracker.Clear();
            throw new UniqueConstraintViolationException(pg.ConstraintName, ex);
        }
    }
}
