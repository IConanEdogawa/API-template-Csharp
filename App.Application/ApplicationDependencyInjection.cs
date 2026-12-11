using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace App.Application
{
    public static class ApplicationDependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
            services.AddMemoryCache();
            return services;
        }
    }
}
