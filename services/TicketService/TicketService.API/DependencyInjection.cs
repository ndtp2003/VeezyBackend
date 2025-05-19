using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TicketService.Application.Interfaces;
using TicketService.Application.Services;
using TicketService.Application.Mappings;
using Data.Mongo;

namespace TicketService.API
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddTicketServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Add MongoDB
            services.Configure<MongoDbSettings>(configuration.GetSection("MongoDbSettings"));
            services.AddSingleton<MongoDbContext>();

            // Add AutoMapper
            services.AddAutoMapper(typeof(TicketMappingProfile));

            // Add Services
            services.AddScoped<ITicketService, Application.Services.TicketService>();

            return services;
        }
    }
} 