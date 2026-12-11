using App.Application.Abstractions;
using App.Infrastructure.Caching;
using App.Infrastructure.Health;
#if (rabbitmq)
using App.Infrastructure.Messaging;
#endif
using App.Infrastructure.Persistence;
using App.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure
{
    public static class InfrastructureDependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' is not configured. Use user-secrets or the ConnectionStrings__DefaultConnection environment variable.");

            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
            services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

            services.Configure<PasswordHashingOptions>(configuration.GetSection(PasswordHashingOptions.SectionName));
            services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

            services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
            services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddApiAuthentication(configuration);
            services.AddAppCache(configuration);
#if (rabbitmq)
            services.AddMessaging(configuration);
#endif
            services.AddAppHealthChecks(configuration);
            return services;
        }
    }
}
