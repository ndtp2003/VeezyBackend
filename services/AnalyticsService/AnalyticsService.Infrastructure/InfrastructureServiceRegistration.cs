using Microsoft.Extensions.DependencyInjection;
using AnalyticsService.Application.Interfaces;
using AnalyticsService.Infrastructure.Repositories;
using AnalyticsService.Infrastructure.Services;

namespace AnalyticsService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            // Register repositories
            services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();

            // Register services
            services.AddScoped<IAnalyticsService, AnalyticsServiceImpl>();

            return services;
        }
    }
} 