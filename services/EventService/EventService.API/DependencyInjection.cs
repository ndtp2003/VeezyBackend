using Microsoft.Extensions.DependencyInjection;
using EventService.Infrastructure;

namespace EventService.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Đăng ký các service từ Infrastructure
            services.AddInfrastructureServices(configuration);
            return services;
        }
    }
} 