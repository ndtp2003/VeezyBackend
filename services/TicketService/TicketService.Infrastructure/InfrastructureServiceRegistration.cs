using Microsoft.Extensions.DependencyInjection;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Infrastructure.Repositories;
using TicketService.Infrastructure.Services;
using Data.Postgre;
using Microsoft.Extensions.Configuration;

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

            // Register services
            services.AddScoped<ITicketService, Services.TicketService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<ITicketIssuedService, TicketIssuedService>();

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
            services.AddScoped<IEmailService, EmailService>();

            return services;
        }
    }
} 