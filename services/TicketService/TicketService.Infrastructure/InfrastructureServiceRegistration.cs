using Microsoft.Extensions.DependencyInjection;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Infrastructure.Repositories;
using TicketService.Infrastructure.Services;
using Data.Postgre;
using Data.Mongo;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using NotificationService.Application.Interfaces;
using NotificationService.Infrastructure.Services;
using IdentityService.Application.Interfaces;
using IdentityService.Infrastructure.Repositories;

namespace TicketService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Register repositories
            services.AddScoped<ITicketRepository, TicketRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();
            services.AddScoped<ITicketIssuedRepository, TicketIssuedRepository>();
            services.AddScoped<IFundRepository, FundRepository>();

            // Register services
            services.AddScoped<ITicketService, Services.TicketService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<ITicketIssuedService, TicketIssuedService>();
            services.AddScoped<IFundService, FundService>();
            
            // ✅ NEW: Register cleanup service
            services.AddScoped<IOrderCleanupService, OrderCleanupService>();
            
            // ✅ NEW: Register background job service
            services.AddScoped<IBackgroundJobService, BackgroundJobService>();
            
            // ✅ NEW: Register payment rollback service
            services.AddScoped<IPaymentRollbackService, PaymentRollbackService>();
            
            // ✅ NEW: Register hosted service for production (conditional)
            // Note: Chỉ enable trong production hoặc khi có config EnableScheduledCleanup = true
            if (configuration.GetValue<bool>("EnableScheduledCleanup", false))
            {
                services.AddHostedService<OrderCleanupHostedService>();
            }

            // ✅ NEW: Register WithdrawalEnableHostedService (enable by default, có thể thêm config nếu muốn)
            if (configuration.GetValue<bool>("EnableScheduledWithdrawalEnable", true))
            {
                services.AddHostedService<WithdrawalEnableHostedService>();
            }

            // Register VnPay services
            services.AddScoped<IVnPayRepository, VnPayRepository>();
            services.AddScoped<IVnPayService, VnPayService>();

            // Register storage service
            services.Configure<SupabaseSettings>(configuration.GetSection("Supabase"));
            services.AddHttpClient();
            services.AddScoped<SupabaseStorageService>();
            services.AddScoped<IStorageService, StorageService>();

            // Register email service
            services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
            services.AddScoped<TicketService.Application.Interfaces.IEmailService, TicketService.Infrastructure.Services.EmailService>();

            // Register notification service  
            services.AddScoped<NotificationService.Application.Interfaces.INotificationService, NotificationService.Infrastructure.Services.NotificationServiceImpl>();

            // Register notification email service
            services.Configure<NotificationService.Infrastructure.Services.NotificationEmailSettings>(configuration.GetSection("EmailSettings"));
            services.AddScoped<NotificationService.Infrastructure.Services.INotificationEmailService, NotificationService.Infrastructure.Services.EmailService>();

            // Register identity services required by notification service
            services.AddScoped<IFollowRepository, FollowRepository>();

            // Đăng ký MongoDB
            services.AddSingleton<IMongoClient>(sp =>
            {
                var configuration = sp.GetRequiredService<IConfiguration>();
                var settings = configuration.GetSection("MongoDbSettings");
                var connectionString = settings["ConnectionString"];
                return new MongoClient(connectionString);
            });
            services.AddScoped<IMongoDatabase>(sp =>
            {
                var configuration = sp.GetRequiredService<IConfiguration>();
                var settings = configuration.GetSection("MongoDbSettings");
                var databaseName = settings["DatabaseName"];
                var client = sp.GetRequiredService<IMongoClient>();
                return client.GetDatabase(databaseName);
            });

            return services;
        }
    }
} 