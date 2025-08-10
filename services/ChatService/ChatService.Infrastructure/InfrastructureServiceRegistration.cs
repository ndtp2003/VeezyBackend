using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using ChatService.Application.Interfaces;
using ChatService.Infrastructure.Repositories;
using ChatService.Infrastructure.Services;

namespace ChatService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Register repositories
            services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
            services.AddScoped<IChatMessageRepository, ChatMessageRepository>();

            // Register services
            services.AddScoped<IChatRoomService, ChatRoomService>();
            services.AddScoped<IChatMessageService, ChatMessageService>();
            services.AddScoped<IAIService, AIService>();
            services.AddScoped<IUserSyncService, UserSyncService>();

            // Register HTTP client for external service communication
            services.AddHttpClient();

            return services;
        }
    }
}
