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
            services.AddScoped<ITicketRepository, TicketRepository>();
            services.AddScoped<ITicketService, TicketService.Infrastructure.Services.TicketService>();

            return services;
        }
    }
} 