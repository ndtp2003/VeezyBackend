using AutoMapper;
using Data.Mongo.Entities;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Mappings;

public class OrderMappingProfile : Profile
{
    public OrderMappingProfile()
    {
        CreateMap<TicketOrder, OrderResponse>();
        CreateMap<TicketOrderItem, OrderItemResponse>();
    }
} 