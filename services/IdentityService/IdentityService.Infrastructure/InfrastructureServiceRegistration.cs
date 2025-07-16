using Microsoft.Extensions.DependencyInjection;
using IdentityService.Application.Interfaces;
using IdentityService.Infrastructure.Repositories;
using IdentityService.Infrastructure.Services;

namespace IdentityService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            // Register repositories
            services.AddScoped<IAccountRepository, AccountRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IVerificationCodeRepository, VerificationCodeRepository>();
            services.AddScoped<IFollowRepository, FollowRepository>();

            // Register services
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<IFollowService, FollowService>();
            
            // ✅ NEW: Register OnlineStatusService
            services.AddScoped<IOnlineStatusService, OnlineStatusService>();

            // ✅ NEW: Register OnlineStatus Cleanup HostedService
            services.AddHostedService<OnlineStatusCleanupService>();

            return services;
        }
    }
} 