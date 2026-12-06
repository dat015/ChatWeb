using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Domain.Common;

namespace ChatWeb.Application.Users;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("user.not_found", "Không tìm thấy người dùng.");
}

public sealed class UserService(IUserRepository users, IChatQueries queries, IPresenceTracker presence)
{
    private const int SearchLimit = 20;
    private const int SearchTermMaxLength = 50;

    public async Task<Result<CurrentUserDto>> GetCurrentAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId, ct);
        return user is null ? UserErrors.NotFound : CurrentUserDto.From(user);
    }

    public async Task<IReadOnlyList<UserSummaryDto>> SearchAsync(Guid userId, string? term, CancellationToken ct)
    {
        var normalized = term?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            return [];
        }

        if (normalized.Length > SearchTermMaxLength)
        {
            normalized = normalized[..SearchTermMaxLength];
        }

        var found = await queries.SearchUsersAsync(normalized, userId, SearchLimit, ct);
        return found.Select(u => u with { IsOnline = presence.IsOnline(u.Id) }).ToList();
    }
}
