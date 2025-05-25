using Microsoft.Extensions.DependencyInjection;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Infrastructure.Repositories;
using TicketService.Infrastructure.Services;

namespace TicketService.Infrastructure
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
        {
            // Register repositories
            services.AddScoped<ITicketRepository, TicketRepository>();
            services.AddScoped<IOrderRepository, OrderRepository>();

            // Register services
            services.AddScoped<ITicketService, Services.TicketService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();

            // AddVnPay Configuration
            services.AddScoped<IVnPayRepository, VnPayRepository>();
            services.AddScoped<IVnPayService, VnPayService>();

            // Register HttpClient for VietQR
            //services.AddHttpClient("VietQR");

            return services;
        }
    }
} 