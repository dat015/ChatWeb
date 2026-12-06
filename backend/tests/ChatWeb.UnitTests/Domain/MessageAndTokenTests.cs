using ChatWeb.Domain.Common;
using ChatWeb.Domain.Messages;
using ChatWeb.Domain.Users;

namespace ChatWeb.UnitTests.Domain;

public class MessageTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CreateText_TrimsContent()
    {
        var message = Message.CreateText(Guid.NewGuid(), Guid.NewGuid(), "  xin chào  ", Now);

        Assert.Equal("xin chào", message.Content);
    }

    [Theory]
    [InlineData("")]
    [InlineData("    ")]
    public void CreateText_RejectsEmptyContent(string content)
    {
        Assert.Throws<DomainException>(() => Message.CreateText(Guid.NewGuid(), Guid.NewGuid(), content, Now));
    }

    [Fact]
    public void CreateText_RejectsTooLongContent()
    {
        var content = new string('a', Message.MaxContentLength + 1);

        Assert.Throws<DomainException>(() => Message.CreateText(Guid.NewGuid(), Guid.NewGuid(), content, Now));
    }

    [Fact]
    public void Delete_BySender_SoftDeletes()
    {
        var sender = Guid.NewGuid();
        var message = Message.CreateText(Guid.NewGuid(), sender, "hello", Now);

        var result = message.Delete(sender, Now.AddMinutes(1));

        Assert.True(result.IsSuccess);
        Assert.True(message.IsDeleted);
        Assert.Equal("hello", message.Content); // vẫn còn trong DB, chỉ ẩn với client
    }

    [Fact]
    public void Delete_BySomeoneElse_IsForbidden()
    {
        var message = Message.CreateText(Guid.NewGuid(), Guid.NewGuid(), "hello", Now);

        var result = message.Delete(Guid.NewGuid(), Now);

        Assert.True(result.IsFailure);
        Assert.Equal(MessageErrors.NotSender, result.Error);
        Assert.False(message.IsDeleted);
    }
}

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private static RefreshToken NewToken() =>
        RefreshToken.Issue(Guid.NewGuid(), "hash", Now.AddDays(7), Now, ip: null, userAgent: null);

    [Fact]
    public void IsActive_UntilExpiredOrRevoked()
    {
        var token = NewToken();

        Assert.True(token.IsActive(Now.AddDays(6)));
        Assert.False(token.IsActive(Now.AddDays(7)));

        token.Revoke(Now.AddHours(1));
        Assert.False(token.IsActive(Now.AddHours(2)));
    }

    [Fact]
    public void WasRotatedWithin_OnlyTrueShortlyAfterRotation()
    {
        var token = NewToken();
        token.Revoke(Now, replacedById: Guid.NewGuid());

        Assert.True(token.WasRotatedWithin(TimeSpan.FromSeconds(30), Now.AddSeconds(10)));
        Assert.False(token.WasRotatedWithin(TimeSpan.FromSeconds(30), Now.AddMinutes(5)));
    }

    [Fact]
    public void WasRotatedWithin_FalseWhenRevokedByLogout()
    {
        var token = NewToken();
        token.Revoke(Now); // đăng xuất: không có token thay thế

        Assert.False(token.WasRotatedWithin(TimeSpan.FromSeconds(30), Now.AddSeconds(1)));
    }

    [Fact]
    public void Issue_TruncatesVeryLongUserAgent()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), "hash", Now.AddDays(1), Now, null, new string('x', 2000));

        Assert.Equal(RefreshToken.UserAgentMaxLength, token.UserAgent!.Length);
    }
}
