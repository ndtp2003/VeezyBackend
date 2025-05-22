using AutoMapper;
using Data.Mongo.Entities;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Mappings
{
    public class TicketMappingProfile : Profile
    {
        public TicketMappingProfile()
        {
            CreateMap<Ticket, TicketResponse>();
        }
    }
} 