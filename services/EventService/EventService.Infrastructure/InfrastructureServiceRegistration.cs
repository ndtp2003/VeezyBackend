using Microsoft.Extensions.DependencyInjection;
using EventService.Application.Interfaces;
using EventService.Infrastructure.Repositories;
using EventService.Infrastructure.Services;

namespace EventService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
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
            services.AddScoped<IEmailService, EmailService>();

            // Register HTTP client for external service communication
            services.AddHttpClient();

            return services;
        }
    }
} 