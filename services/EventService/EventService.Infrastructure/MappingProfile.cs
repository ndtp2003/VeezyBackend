using AutoMapper;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using Data.Mongo.Entities;

namespace EventService.Infrastructure
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // News mappings
            CreateMap<News, NewsResponseDto>();
            CreateMap<CreateNewsDto, News>();
            CreateMap<UpdateNewsDto, News>();

            // Report mappings
            CreateMap<Report, NewsReportResponseDto>();
            CreateMap<ReportNewsDto, Report>();
        }
    }
} 