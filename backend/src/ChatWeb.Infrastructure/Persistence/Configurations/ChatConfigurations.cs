using ChatWeb.Domain.Conversations;
using ChatWeb.Domain.Messages;
using ChatWeb.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatWeb.Infrastructure.Persistence.Configurations;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations", t =>
        {
            t.HasCheckConstraint("ck_conversations_type", "type IN (1, 2)");
            t.HasCheckConstraint(
                "ck_conversations_direct_key",
                "(type = 1 AND direct_key IS NOT NULL) OR (type = 2 AND direct_key IS NULL)");
        });

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Type).HasConversion<short>();
        builder.Property(c => c.Name).HasMaxLength(Conversation.NameMaxLength);
        builder.Property(c => c.DirectKey).HasMaxLength(Conversation.DirectKeyMaxLength);
        builder.HasIndex(c => c.DirectKey).IsUnique();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.CreatedBy)
            .OnDelete(DeleteBehavior.SetNull);

        // Members được truy cập qua field _members (encapsulation): bên ngoài chỉ đọc được.
        builder.HasMany(c => c.Members)
            .WithOne()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ConversationMemberConfiguration : IEntityTypeConfiguration<ConversationMember>
{
    public void Configure(EntityTypeBuilder<ConversationMember> builder)
    {
        builder.ToTable("conversation_members");

        builder.HasKey(m => new { m.ConversationId, m.UserId });
        builder.Property(m => m.Role).HasConversion<short>();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Message>()
            .WithMany()
            .HasForeignKey(m => m.LastReadMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        // "Các cuộc trò chuyện của tôi" tra theo user_id.
        builder.HasIndex(m => m.UserId);
    }
}

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages", t =>
            t.HasCheckConstraint("ck_messages_content_length", $"char_length(content) <= {Message.MaxContentLength}"));

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).UseIdentityAlwaysColumn();
        builder.Property(m => m.Type).HasConversion<short>();
        builder.Property(m => m.Content).IsRequired();
        builder.Ignore(m => m.IsDeleted);

        builder.HasOne<Conversation>()
            .WithMany()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.SetNull);

        // Truy vấn nặng nhất hệ thống: "50 tin mới nhất của cuộc chat X, cũ hơn id Y".
        builder.HasIndex(m => new { m.ConversationId, m.Id })
            .IsDescending(false, true)
            .HasDatabaseName("ix_messages_conversation_id_id_desc");
    }
}
