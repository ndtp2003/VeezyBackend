using Microsoft.Extensions.DependencyInjection;

namespace AnalyticsService.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            // Add any API-specific services here if needed
            return services;
        }
    }
} 