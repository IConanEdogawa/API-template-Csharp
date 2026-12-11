#if (rabbitmq)
using App.Application.Abstractions;
using App.Infrastructure.Persistence;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure.Messaging
{
    public static class MessagingRegistration
    {
        public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
        {
            var host = configuration["RabbitMq:Host"];
            if (string.IsNullOrWhiteSpace(host))
                host = "localhost";

            var port = configuration.GetValue("RabbitMq:Port", 5672);
            if (port is < 1 or > 65535)
                port = 5672;

            var userName = configuration["RabbitMq:Username"] ?? string.Empty;
            var password = configuration["RabbitMq:Password"] ?? string.Empty;
            var virtualHost = configuration["RabbitMq:VirtualHost"];
            if (string.IsNullOrWhiteSpace(virtualHost))
                virtualHost = "/";

            var delayMs = configuration.GetValue("RabbitMq:OutboxQueryDelayMilliseconds", 1000);
            if (delayMs < 50)
                delayMs = 50;

            services.AddScoped<IUserRegisteredPublisher, MassTransitUserRegisteredPublisher>();
            services.AddScoped<IUserRegisteredHandler, LoggingUserRegisteredHandler>();

            services.AddMassTransit(bus =>
            {
                bus.AddConsumer<UserRegisteredConsumer>();
                bus.AddEntityFrameworkOutbox<AppDbContext>(outbox =>
                {
                    outbox.UsePostgres();
                    outbox.QueryDelay = TimeSpan.FromMilliseconds(delayMs);
                    outbox.UseBusOutbox();
                });
                bus.AddConfigureEndpointsCallback((context, _, endpoint) =>
                {
                    endpoint.UseEntityFrameworkOutbox<AppDbContext>(context);
                });
                bus.UsingRabbitMq((context, rabbit) =>
                {
                    rabbit.Host(host, (ushort)port, virtualHost, credentials =>
                    {
                        credentials.Username(userName);
                        credentials.Password(password);
                    });
                    rabbit.ConfigureEndpoints(context);
                });
            });

            return services;
        }
    }
}
#endif
