using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Data.Mongo.Entities;
using EventService.Application.DTOs.Responses;

namespace EventService.Application.Mappings
{
    public class NewsMappingProfile
    {
        public static NewsResponseDto MapToResponseDto(News news)
        {
            string status;
            if (news.IsApprove == NewsStatus.Approved)
            {
                status = "Approved";
            }
            else if (news.IsApprove == NewsStatus.Rejected)
            {
                status = "Rejected";
            }
            else
            {
                status = "Pending";
            }

            return new NewsResponseDto
            {
                NewsId = news.NewsId,
                EventId = news.EventId,
                NewsDescription = news.NewsDescription,
                NewsTitle = news.NewsTitle,
                NewsContent = news.NewsContent,
                AuthorId = news.AuthorId,
                ImageUrl = news.ImageUrl,
                Status = news.Status,
                IsApprove = status,
                CreatedAt = news.GetCreatedAtInVietnamTime(),
                UpdatedAt = news.GetUpdatedAtInVietnamTime(),
                RejectionReason = news.RejectionReason
            };
        }

        public static NewsResponseDto MapToResponseMobileDto(News news, string authorName)
        {
            return new NewsResponseDto
            {
                NewsId = news.NewsId,
                EventId = news.EventId,
                NewsDescription = news.NewsDescription,
                NewsTitle = news.NewsTitle,
                NewsContent = news.NewsContent,
                AuthorId = news.AuthorId,
                AuthorName = authorName,
                ImageUrl = news.ImageUrl,
                Status = news.Status,
                CreatedAt = news.GetCreatedAtInVietnamTime(),
                UpdatedAt = news.GetUpdatedAtInVietnamTime()
            };
        }

        public static NewsResponseDto MapToResponseWithEventNameDto(News news, string authorName, string? eventName)
        {
            return new NewsResponseDto
            {
                NewsId = news.NewsId,
                EventId = news.EventId,
                EventName = eventName ?? " ",
                NewsDescription = news.NewsDescription,
                NewsTitle = news.NewsTitle,
                NewsContent = news.NewsContent,
                AuthorId = news.AuthorId,
                AuthorName = authorName,
                ImageUrl = news.ImageUrl,
                Status = news.Status,
                CreatedAt = news.GetCreatedAtInVietnamTime(),
                UpdatedAt = news.GetUpdatedAtInVietnamTime()
            };
        }

        public static NewsResponseHomeDto MapToResponseHomeDto(News news)
        {
            return new NewsResponseHomeDto
            {
                NewsId = news.NewsId,
                NewsDescription = news.NewsDescription,
                NewsTitle = news.NewsTitle,
                ImageUrl = news.ImageUrl,
                CreatedAt = news.GetCreatedAtInVietnamTime(),
                UpdatedAt = news.GetUpdatedAtInVietnamTime()
            };
        }
    }
}
