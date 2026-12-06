using ChatWeb.Application.Auth;
using ChatWeb.Application.Conversations;
using ChatWeb.Application.Messages;
using ChatWeb.Application.Presence;
using ChatWeb.Application.Users;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ChatWeb.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // TimeProvider thay cho DateTime.UtcNow: test có thể "đóng băng" thời gian.
        services.TryAddSingleton(TimeProvider.System);

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Singleton);

        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<ConversationService>();
        services.AddScoped<MessageService>();
        services.AddScoped<PresenceService>();

        return services;
    }
}
