using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using EventService.Application.Interfaces;
using EventService.Infrastructure.Repositories;
using EventService.Infrastructure.Services;
using NotificationService.Infrastructure.Services;

namespace EventService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Register repositories
            services.AddScoped<IEventRepository, EventRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IDiscountCodeRepository, DiscountCodeRepository>();
            services.AddScoped<INewsRepository, NewsRepository>();
            services.AddScoped<IFundRepository, FundRepository>();

            // Register services
            services.AddScoped<IEventService, Services.EventService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IDiscountCodeService, DiscountCodeService>();
            services.AddScoped<INewsService, NewsService>();
            services.AddScoped<IStorageService, StorageService>();
            // Register EmailService for EventService
            services.AddScoped<IEmailService, EventService.Infrastructure.Services.EmailService>();
            // Register NotificationEmailService for NotificationService
            services.Configure<NotificationService.Infrastructure.Services.NotificationEmailSettings>(configuration.GetSection("EmailSettings"));
            services.AddScoped<NotificationService.Infrastructure.Services.INotificationEmailService, NotificationService.Infrastructure.Services.EmailService>();

            // Register HTTP client for external service communication
            services.AddHttpClient();

            return services;
        }
    }
} 