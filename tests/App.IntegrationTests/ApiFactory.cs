#if (rabbitmq)
using App.Domain.Events;
using App.Infrastructure.Messaging;
#endif
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
#if (rabbitmq)
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
#endif
#if (redis)
using Testcontainers.Redis;
#endif
#if (rabbitmq)
using Testcontainers.RabbitMq;
#endif
using Testcontainers.PostgreSql;

namespace App.IntegrationTests
{
    public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
#if (redis)
        private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();
#endif
#if (rabbitmq)
        private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder("rabbitmq:3-management-alpine")
            .WithUsername("guest")
            .WithPassword("guest")
            .Build();
#endif

        public async Task InitializeAsync()
        {
            await _postgres.StartAsync();
#if (redis)
            await _redis.StartAsync();
#endif
#if (rabbitmq)
            await _rabbit.StartAsync();
#endif
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _postgres.GetConnectionString());
            Environment.SetEnvironmentVariable("Jwt__SigningKey", "integration-test-signing-key-32bytes!");
            Environment.SetEnvironmentVariable("Jwt__Issuer", "App");
            Environment.SetEnvironmentVariable("Jwt__Audience", "App");
            Environment.SetEnvironmentVariable("Jwt__ExpiryMinutes", "60");
            Environment.SetEnvironmentVariable("RateLimiting__PermitLimit", "1000");
            Environment.SetEnvironmentVariable("RateLimiting__WindowSeconds", "60");
            Environment.SetEnvironmentVariable("PasswordHashing__WorkFactor", "4");
#if (redis)
            Environment.SetEnvironmentVariable("ConnectionStrings__Redis", _redis.GetConnectionString());
            Environment.SetEnvironmentVariable("Redis__Enabled", "true");
#else
            Environment.SetEnvironmentVariable("Redis__Enabled", "false");
#endif
#if (rabbitmq)
            Environment.SetEnvironmentVariable("RabbitMq__Host", _rabbit.Hostname);
            Environment.SetEnvironmentVariable("RabbitMq__Port", _rabbit.GetMappedPublicPort(5672).ToString());
            Environment.SetEnvironmentVariable("RabbitMq__Username", "guest");
            Environment.SetEnvironmentVariable("RabbitMq__Password", "guest");
            Environment.SetEnvironmentVariable("RabbitMq__VirtualHost", "/");
            Environment.SetEnvironmentVariable("RabbitMq__OutboxQueryDelayMilliseconds", "200");
#endif
        }

        public new async Task DisposeAsync()
        {
            await base.DisposeAsync();
            await _postgres.DisposeAsync();
#if (redis)
            await _redis.DisposeAsync();
#endif
#if (rabbitmq)
            await _rabbit.DisposeAsync();
#endif
        }

#if (rabbitmq)
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IUserRegisteredHandler>();
                services.AddSingleton<CapturingUserRegisteredHandler>();
                services.AddSingleton<IUserRegisteredHandler>(provider => provider.GetRequiredService<CapturingUserRegisteredHandler>());
            });
        }

        public CapturingUserRegisteredHandler Events => Services.GetRequiredService<CapturingUserRegisteredHandler>();
#endif
    }

#if (rabbitmq)
    public sealed class CapturingUserRegisteredHandler : IUserRegisteredHandler
    {
        private readonly System.Collections.Concurrent.ConcurrentQueue<UserRegistered> _events = new();

        public IReadOnlyCollection<UserRegistered> Snapshot() => _events.ToArray();

        public Task HandleAsync(UserRegistered message, CancellationToken cancellationToken)
        {
            _events.Enqueue(message);
            return Task.CompletedTask;
        }
    }
#endif

    [CollectionDefinition(ApiCollection.Name)]
    public sealed class ApiCollection : ICollectionFixture<ApiFactory>
    {
        public const string Name = "Api";
    }
}
