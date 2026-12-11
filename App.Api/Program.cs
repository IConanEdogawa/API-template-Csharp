using System.Reflection;
using System.Text;
using System.Threading.RateLimiting;
using App.Api.ExceptionHandling;
using App.Api.Swagger;
using App.Application;
using App.Infrastructure;
using App.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration).ReadFrom.Services(services));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithBearer();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var permitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 5);
var windowSeconds = builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60);
if (permitLimit < 1)
    permitLimit = 5;
if (windowSeconds < 1)
    windowSeconds = 60;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        if (context.Request.Path.StartsWithSegments("/health"))
            return RateLimitPartition.GetNoLimiter("health");

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0
            });
    });
});

var web = builder.Build();

if (!IsEfDesignTime())
{
    ValidateRequiredSettings(web);
    await MigrateDatabaseAsync(web);
}

if (web.Environment.IsDevelopment())
{
    web.UseSwagger();
    web.UseSwaggerUI();
}

web.UseSerilogRequestLogging();
web.UseExceptionHandler();

if (!web.Environment.IsDevelopment() && !web.Environment.IsEnvironment("Testing"))
{
    web.UseHsts();
    if (web.Configuration.GetValue("HttpsRedirection:Enabled", false))
        web.UseHttpsRedirection();
}

web.UseRateLimiter();
web.UseAuthentication();
web.UseAuthorization();
web.MapControllers();
web.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = registration => registration.Name is "postgres" or "redis" or "rabbitmq",
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                error = entry.Value.Exception?.Message
            })
        };
        await context.Response.WriteAsJsonAsync(payload);
    }
});
web.Run();

static bool IsEfDesignTime() =>
    string.Equals(Assembly.GetEntryAssembly()?.GetName().Name, "ef", StringComparison.OrdinalIgnoreCase);

static void ValidateRequiredSettings(WebApplication web)
{
    var signingKey = web.Configuration["Jwt:SigningKey"];
    if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
        throw new InvalidOperationException(
            "Jwt:SigningKey must be provided via user-secrets or the Jwt__SigningKey environment variable and must be at least 32 bytes.");

#if (rabbitmq)
    var rabbitUser = web.Configuration["RabbitMq:Username"];
    var rabbitPassword = web.Configuration["RabbitMq:Password"];
    if (string.IsNullOrWhiteSpace(rabbitUser) || string.IsNullOrWhiteSpace(rabbitPassword))
        throw new InvalidOperationException(
            "RabbitMq:Username and RabbitMq:Password must be provided via user-secrets or environment variables.");
#endif
}

static async Task MigrateDatabaseAsync(WebApplication web)
{
    const int attempts = 10;
    for (var attempt = 1; attempt <= attempts; attempt++)
    {
        try
        {
            await using var scope = web.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            return;
        }
        catch (Exception exception) when (attempt < attempts)
        {
            web.Logger.LogWarning(exception, "Database migration attempt {Attempt} failed", attempt);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

public partial class Program
{
}
