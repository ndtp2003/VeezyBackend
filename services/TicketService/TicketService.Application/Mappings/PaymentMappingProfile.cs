using AutoMapper;
using Data.Mongo.Entities;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Mappings;

public class PaymentMappingProfile : Profile
{
    public PaymentMappingProfile()
    {
        CreateMap<Payment, PaymentFinalResponse>();
    }
} 