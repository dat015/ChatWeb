using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Security;
using ChatWeb.Application.Auth;
using ChatWeb.Domain.Users;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatWeb.UnitTests.Application;

/// <summary>
/// Test use-case mà không cần database: Application chỉ phụ thuộc interface,
/// nên thay repository thật bằng bản fake chạy trong bộ nhớ.
/// </summary>
public class AuthServiceTests
{
    private const string Password = "Secret123";

    private readonly FixedTime _time = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));
    private readonly InMemoryUsers _users = new();
    private readonly InMemoryRefreshTokens _tokens = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _users,
            _tokens,
            new NoopUnitOfWork(),
            new PlainPasswordHasher(),
            new FakeTokenService(_time),
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            _time,
            NullLogger<AuthService>.Instance);
    }

    private static ClientInfo Client => new(null, "unit-test");

    private async Task<AuthResult> RegisterAsync() =>
        (await _sut.RegisterAsync(new RegisterRequest("alice", "alice@test.local", Password, "Alice"), Client, default)).Value;

    [Fact]
    public async Task Register_WithTakenUsername_ReturnsConflict()
    {
        await RegisterAsync();

        var result = await _sut.RegisterAsync(new RegisterRequest("alice", "other@test.local", Password, "A"), Client, default);

        Assert.Equal(AuthErrors.UsernameTaken, result.Error);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsGenericError()
    {
        await RegisterAsync();

        var result = await _sut.LoginAsync(new LoginRequest("alice", "WrongPass1"), Client, default);

        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
    }

    [Fact]
    public async Task Refresh_RotatesToken()
    {
        var session = await RegisterAsync();

        var refreshed = await _sut.RefreshAsync(session.RefreshToken, Client, default);

        Assert.True(refreshed.IsSuccess);
        Assert.NotEqual(session.RefreshToken, refreshed.Value.RefreshToken);
        Assert.True(_tokens.Find(session.RefreshToken)!.IsRevoked);
    }

    [Fact]
    public async Task Refresh_ConcurrentReuseWithinGracePeriod_DoesNotKillOtherSessions()
    {
        var session = await RegisterAsync();
        var winner = await _sut.RefreshAsync(session.RefreshToken, Client, default);

        _time.Advance(TimeSpan.FromSeconds(2)); // tab thứ 2 gửi token cũ ngay sau đó
        var loser = await _sut.RefreshAsync(session.RefreshToken, Client, default);

        Assert.True(loser.IsFailure);
        Assert.False(_tokens.Find(winner.Value.RefreshToken)!.IsRevoked);
    }

    [Fact]
    public async Task Refresh_ReuseOfOldToken_RevokesAllSessions()
    {
        var session = await RegisterAsync();
        var current = await _sut.RefreshAsync(session.RefreshToken, Client, default);

        _time.Advance(TimeSpan.FromHours(1)); // kẻ gian dùng token cũ đánh cắp được
        var attack = await _sut.RefreshAsync(session.RefreshToken, Client, default);

        Assert.True(attack.IsFailure);
        Assert.True(_tokens.Find(current.Value.RefreshToken)!.IsRevoked);
    }

    [Fact]
    public async Task Logout_RevokesToken_AndIsIdempotent()
    {
        var session = await RegisterAsync();

        await _sut.LogoutAsync(session.RefreshToken, default);
        await _sut.LogoutAsync(session.RefreshToken, default);
        await _sut.LogoutAsync("token-khong-ton-tai", default);

        Assert.True((await _sut.RefreshAsync(session.RefreshToken, Client, default)).IsFailure);
    }

    // ---------------- Fakes ----------------

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public void Advance(TimeSpan by) => _now += by;

        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class InMemoryUsers : IUserRepository
    {
        private readonly List<User> _items = [];

        public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(_items.FirstOrDefault(u => u.Id == id));

        public Task<User?> FindByUsernameOrEmailAsync(string value, CancellationToken ct) =>
            Task.FromResult(_items.FirstOrDefault(u =>
                u.Username.Equals(value, StringComparison.OrdinalIgnoreCase) || u.Email.Equals(value, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> UsernameExistsAsync(string username, CancellationToken ct) =>
            Task.FromResult(_items.Exists(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
            Task.FromResult(_items.Exists(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> ExistsActiveAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(_items.Exists(u => u.Id == id && u.IsActive));

        public void Add(User user) => _items.Add(user);
    }

    private sealed class InMemoryRefreshTokens : IRefreshTokenRepository
    {
        private readonly List<RefreshToken> _items = [];

        public RefreshToken? Find(string rawToken) => _items.FirstOrDefault(t => t.TokenHash == FakeTokenService.Hash(rawToken));

        public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct) =>
            Task.FromResult(_items.FirstOrDefault(t => t.TokenHash == tokenHash));

        public Task RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
        {
            _items.Where(t => t.UserId == userId).ToList().ForEach(t => t.Revoke(now));
            return Task.CompletedTask;
        }

        public void Add(RefreshToken token) => _items.Add(token);
    }

    private sealed class NoopUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class PlainPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hashed:" + password;

        public PasswordCheck Verify(string passwordHash, string password) =>
            passwordHash == Hash(password) ? PasswordCheck.Success : PasswordCheck.Failed;
    }

    private sealed class FakeTokenService(TimeProvider time) : ITokenService
    {
        public static string Hash(string raw) => "h:" + raw;

        public AccessToken CreateAccessToken(User user) => new("access-" + user.Id, time.GetUtcNow().AddMinutes(15));

        public RefreshTokenValue CreateRefreshToken()
        {
            var raw = Guid.NewGuid().ToString("N");
            return new RefreshTokenValue(raw, Hash(raw), time.GetUtcNow().AddDays(7));
        }

        public string HashRefreshToken(string rawToken) => Hash(rawToken);
    }
}
