using ChatWeb.Application.Abstractions.Persistence;
using ChatWeb.Application.Abstractions.Queries;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Application.Abstractions.Security;
using ChatWeb.Infrastructure.Persistence;
using ChatWeb.Infrastructure.Persistence.Queries;
using ChatWeb.Infrastructure.Persistence.Repositories;
using ChatWeb.Infrastructure.Realtime;
using ChatWeb.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChatWeb.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Thiếu ConnectionStrings:Default. Đặt bằng: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\"");

        services.AddDbContext<AppDbContext>(options => options
            // Tự thử lại khi lỗi mạng/DB tạm thời (vd: PostgreSQL vừa khởi động lại).
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention());

        // Cùng 1 instance DbContext trong 1 request => repository và unit of work chia sẻ 1 transaction.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IChatQueries, ChatQueries>();

        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IPresenceTracker, InMemoryPresenceTracker>();

        return services;
    }

    /// <summary>Tự chạy migration khi khởi động. Chỉ dùng cho môi trường dev.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}
