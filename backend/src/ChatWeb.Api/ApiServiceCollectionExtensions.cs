using System.Text.Json.Serialization;
using ChatWeb.Api.Common;
using ChatWeb.Api.Hubs;
using ChatWeb.Application.Abstractions.Realtime;
using ChatWeb.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ChatWeb.Api;

public static class ApiServiceCollectionExtensions
{
    public const string HubPath = "/hubs/chat";

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Enum trả về dạng chuỗi "direct"/"group" thay vì số 1/2: frontend đọc dễ hơn.
        var enumConverter = new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase);
        services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(enumConverter));

        services.AddJwtAuthentication();
        services.AddAuthorization();
        services.AddRateLimitPolicies();
        services.AddCorsFromConfiguration(configuration);

        services.AddSignalR(o =>
            {
                o.MaximumReceiveMessageSize = 32 * 1024;
                // Thứ tự filter = thứ tự chạy: bắt lỗi bao ngoài, rồi tới giới hạn tốc độ.
                o.AddFilter<HubExceptionFilter>();
                o.AddFilter<HubRateLimitFilter>();
            })
            .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(enumConverter));

        services.AddSingleton<HubRateLimitFilter>();
        services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();
        services.AddScoped<IChatNotifier, SignalRChatNotifier>();

        return services;
    }

    private static void AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Cấu hình JwtBearer lấy từ JwtOptions (đã được validate), không đọc config 2 lần.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false; // giữ nguyên tên claim "sub", "name"
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.CreateSigningKey(),
                    NameClaimType = JwtRegisteredClaimNames.Name,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };

                // WebSocket trên trình duyệt không gửi được header Authorization,
                // nên SignalR gửi token qua query string ?access_token=... (chỉ chấp nhận cho đường dẫn hub).
                bearer.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(HubPath))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                };
            });
    }

    /// <summary>
    /// Lúc dev, Vite proxy giúp frontend và API cùng origin nên không cần CORS.
    /// Khi deploy tách domain thì khai báo Cors:AllowedOrigins trong appsettings.
    /// </summary>
    private static void AddCorsFromConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(o => o.AddDefaultPolicy(policy =>
        {
            if (origins.Length > 0)
            {
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
            }
        }));
    }
}
