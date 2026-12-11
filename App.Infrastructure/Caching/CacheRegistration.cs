using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure.Caching
{
    public static class CacheRegistration
    {
        public static IServiceCollection AddAppCache(this IServiceCollection services, IConfiguration configuration)
        {
#if (redis)
            var enabled = !string.Equals(configuration["Redis:Enabled"], "false", StringComparison.OrdinalIgnoreCase);
            var redis = configuration.GetConnectionString("Redis");
            if (enabled && !string.IsNullOrWhiteSpace(redis))
            {
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redis;
                    options.InstanceName = "App:";
                });
                return services;
            }
#endif
            services.AddDistributedMemoryCache();
            return services;
        }
    }
}
