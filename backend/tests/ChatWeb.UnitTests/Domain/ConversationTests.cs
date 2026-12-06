using ChatWeb.Domain.Common;
using ChatWeb.Domain.Conversations;

namespace ChatWeb.UnitTests.Domain;

public class ConversationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BuildDirectKey_IsTheSame_RegardlessOfOrder()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        Assert.Equal(Conversation.BuildDirectKey(alice, bob), Conversation.BuildDirectKey(bob, alice));
    }

    [Fact]
    public void CreateDirect_AddsBothUsersAsMembers()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();

        var conversation = Conversation.CreateDirect(alice, bob, Now);

        Assert.Equal(ConversationType.Direct, conversation.Type);
        Assert.True(conversation.HasMember(alice));
        Assert.True(conversation.HasMember(bob));
        Assert.Equal(2, conversation.Members.Count);
    }

    [Fact]
    public void CreateDirect_WithSelf_Throws()
    {
        var alice = Guid.NewGuid();

        Assert.Throws<DomainException>(() => Conversation.CreateDirect(alice, alice, Now));
    }

    [Fact]
    public void RecordMessage_NeverMovesBackwards()
    {
        var conversation = Conversation.CreateDirect(Guid.NewGuid(), Guid.NewGuid(), Now);

        conversation.RecordMessage(Now.AddMinutes(5));
        conversation.RecordMessage(Now.AddMinutes(1)); // tin tới muộn

        Assert.Equal(Now.AddMinutes(5), conversation.LastMessageAt);
    }

    [Fact]
    public void MarkReadUpTo_NeverMovesBackwards()
    {
        var alice = Guid.NewGuid();
        var member = Conversation.CreateDirect(alice, Guid.NewGuid(), Now).Members.Single(m => m.UserId == alice);

        member.MarkReadUpTo(10);
        member.MarkReadUpTo(7);

        Assert.Equal(10, member.LastReadMessageId);
    }
}
