using AutoMapper;
using Data.Mongo.Entities;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Mappings;

/// <summary>
/// AutoMapper profile cho BackgroundJob entities
/// </summary>
public class BackgroundJobMappingProfile : Profile
{
    public BackgroundJobMappingProfile()
    {
        CreateMap<BackgroundJob, BackgroundJobResponse>();
    }
} 