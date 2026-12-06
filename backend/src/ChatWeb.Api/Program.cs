using ChatWeb.Api;
using ChatWeb.Api.Endpoints;
using ChatWeb.Api.Hubs;
using ChatWeb.Application;
using ChatWeb.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Composition root: nơi DUY NHẤT nối các tầng với nhau qua Dependency Injection.
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapAuthEndpoints();
app.MapChatEndpoints();
app.MapHub<ChatHub>(ApiServiceCollectionExtensions.HubPath);

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
}

await app.RunAsync();
