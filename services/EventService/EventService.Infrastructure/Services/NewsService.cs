using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Application.Mappings;
using EventService.Infrastructure.Repositories;

namespace EventService.Infrastructure.Services
{
    public class NewsService : INewsService
    {
        private readonly INewsRepository _newsRepository;
        private readonly IEventRepository _eventRepository;

        public NewsService(INewsRepository newsRepository, IEventRepository eventRepository)
        {
            _newsRepository = newsRepository;
            _eventRepository = eventRepository;
        }

        public async Task<ApiResponse<NewsResponseDto>> CreateNewsAsync(CreateNewsDto newsDto)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(newsDto.EventId))
                {
                    Guid eventId = Guid.Parse(newsDto.EventId);
                    var eventDetail = _eventRepository.GetEventByIdAsync(eventId);
                    if (eventDetail == null) {
                        return ApiResponse<NewsResponseDto>.Fail(404, $"Event with ID {newsDto.EventId} not found.");
                    }
                }

                bool check = await _eventRepository.CheckUserExist(newsDto.AuthorId);
                if (!check)
                {
                    return ApiResponse<NewsResponseDto>.Fail(404, $"User with ID {newsDto.AuthorId} not found.");
                }

                var news = new News
                {
                    NewsId = Guid.NewGuid(),
                    AuthorId = newsDto.AuthorId,
                    EventId = newsDto.EventId,
                    NewsTitle = newsDto.NewsTitle,
                    NewsDescription = newsDto.NewsDescription,
                    NewsContent = newsDto.NewsContent,
                    Status = true,

                    ImageUrl = string.IsNullOrWhiteSpace(newsDto.ImageUrl)
                    ? "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg" :
                    newsDto.ImageUrl,

                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var result = await _newsRepository.CreateNewsAsync(news);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while creating the news.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> GetNewsByIdAsync(Guid newsId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByIdAsync(newsId);
                if (news == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(news));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while retrieving the news.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsActiveAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsActiveAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsInactiveAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsInactiveAsync();
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByAuthorAsync(PaginationRequestDto pagination, string authorId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByAuthorAsync(authorId);
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByEventAsync(PaginationRequestDto pagination, string eventId)
        {
            try
            {
                var news = await _newsRepository.GetNewsByEventAsync(eventId);
                var paginatedNews = PaginateNews(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>> GetAllNewsHomeAsync(PaginationRequestDto pagination)
        {
            try
            {
                var news = await _newsRepository.GetAllNewsHomeAsync();
                var paginatedNews = PaginateNewsHome(news, pagination);
                return ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>.Success(paginatedNews);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>.Fail(500, "An error occurred while retrieving approved news.");
            }
        }

        public async Task<ApiResponse<NewsResponseDto>> UpdateNewsAsync(Guid newsId, UpdateNewsDto newsDto)
        {
            try
            {
                var existingNews = await _newsRepository.GetNewsByIdAsync(newsId);
                if (existingNews == null)
                    return ApiResponse<NewsResponseDto>.Fail(404, $"News with ID {newsId} not found.");

                if (!string.IsNullOrWhiteSpace(newsDto.EventId))
                {
                    Guid eventId = Guid.Parse(newsDto.EventId);
                    var eventDetail = _eventRepository.GetEventByIdAsync(eventId);
                    if (eventDetail != null)
                    {
                        return ApiResponse<NewsResponseDto>.Fail(404, $"Event with ID {newsDto.EventId} not found.");
                    }
                }

                bool check = await _eventRepository.CheckUserExist(newsDto.AuthorId);
                if (!check)
                {
                    return ApiResponse<NewsResponseDto>.Fail(404, $"User with ID {newsDto.AuthorId} not found.");
                }

                existingNews.NewsDescription = newsDto.NewsDescription;
                existingNews.NewsContent = newsDto.NewsContent;
                existingNews.NewsTitle = newsDto.NewsTitle;
                existingNews.UpdatedAt = DateTime.UtcNow;
                existingNews.Status = newsDto.Status;
                existingNews.EventId = newsDto.EventId;


                var result = await _newsRepository.UpdateNewsAsync(existingNews);
                return ApiResponse<NewsResponseDto>.Success(NewsMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsResponseDto>.Fail(500, "An error occurred while updating the news.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteNewsAsync(Guid newsId)
        {
            try
            {
                var result = await _newsRepository.DeleteNewsAsync(newsId);
                return result 
                    ? ApiResponse<bool>.Success(true) 
                    : ApiResponse<bool>.Fail(404, $"Category with ID {newsId} not found.");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deleting the category.");
            }
        }

        private PaginatedResponseDto<NewsResponseDto> PaginateNews(List<News> news, PaginationRequestDto pagination)
        {
            var totalItems = news.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = news
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(NewsMappingProfile.MapToResponseDto)
                .ToList();

            return new PaginatedResponseDto<NewsResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }
        private PaginatedResponseDto<NewsResponseHomeDto> PaginateNewsHome(List<News> news, PaginationRequestDto pagination)
        {
            var totalItems = news.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = news
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(NewsMappingProfile.MapToResponseHomeDto)
                .ToList();

            return new PaginatedResponseDto<NewsResponseHomeDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }
    }
} 