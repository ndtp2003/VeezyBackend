using MongoDB.Driver;
using Data.Mongo.Entities;
using FeedbackService.Application.Common;
using FeedbackService.Application.Interfaces;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using Gateway.Hubs;

namespace FeedbackService.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IMongoDatabase _database;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(IMongoDatabase database, IHubContext<NotificationHub> hubContext)
        {
            _database = database;
            _hubContext = hubContext;
        }
    }
} 