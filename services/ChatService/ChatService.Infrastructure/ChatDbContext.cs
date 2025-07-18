using MongoDB.Driver;
using ChatService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace ChatService.Infrastructure
{
    public class ChatDbContext
    {
        private readonly IMongoDatabase _database;

        public ChatDbContext(IConfiguration configuration)
        {
            // Sử dụng connection string từ MongoDbSettings
            var connectionString = configuration["MongoDbSettings:ConnectionString"];
            var client = new MongoClient(connectionString);
            
            // Tên database riêng cho chat
            var databaseName = configuration["MongoDbSettings:DatabaseName"] ?? "VeezyChatDB";
            _database = client.GetDatabase(databaseName);
        }

        // Collections cho chat
        public IMongoCollection<ChatRoom> ChatRooms => _database.GetCollection<ChatRoom>("ChatRooms");
        public IMongoCollection<ChatMessage> ChatMessages => _database.GetCollection<ChatMessage>("ChatMessages");
        public IMongoCollection<ChatParticipant> ChatParticipants => _database.GetCollection<ChatParticipant>("ChatParticipants");
        public IMongoCollection<ChatAttachment> ChatAttachments => _database.GetCollection<ChatAttachment>("ChatAttachments");
        
        // Collections đồng bộ từ database chính
        public IMongoCollection<ChatUser> ChatUsers => _database.GetCollection<ChatUser>("ChatUsers");
    }
} 