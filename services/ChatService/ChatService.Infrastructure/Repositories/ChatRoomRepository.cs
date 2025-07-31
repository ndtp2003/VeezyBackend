using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using MongoDB.Driver;
using Microsoft.Extensions.Logging;

namespace ChatService.Infrastructure.Repositories
{
    public class ChatRoomRepository : IChatRoomRepository
        // These methods already exist in repository:
        // Task<ChatRoom?> GetByIdAsync(string id)
        // Task<ChatRoom> UpdateAsync(ChatRoom chatRoom)
        // No changes needed here for basic get/update by id
    {
        private readonly IMongoCollection<ChatRoom> _chatRooms;
        private readonly IMongoCollection<ChatParticipant> _participants;
        private readonly IMongoCollection<ChatUser> _chatUsers;
        private readonly ILogger<ChatRoomRepository> _logger;

        public ChatRoomRepository(ChatDbContext context, ILogger<ChatRoomRepository> logger)
        {
            _chatRooms = context.ChatRooms;
            _participants = context.ChatParticipants;
            _chatUsers = context.ChatUsers;
            _logger = logger;
        }

        public async Task<ChatRoom> CreateAsync(ChatRoom chatRoom)
        {
            // Thêm log kiểm tra ghi dữ liệu
            _logger.LogInformation("[Mongo] InsertOneAsync ChatRoom: Id={Id}, Name={Name}, Type={Type}, CreatedByUserId={CreatedByUserId}, Participants=[{Participants}], CreatedAt={CreatedAt}, Collection={Collection}, Database={Database}",
                chatRoom.Id, chatRoom.Name, chatRoom.Type, chatRoom.CreatedByUserId, string.Join(",", chatRoom.ParticipantIds ?? new List<string>()), chatRoom.CreatedAt, _chatRooms.CollectionNamespace.CollectionName, _chatRooms.Database.DatabaseNamespace.DatabaseName);
            await _chatRooms.InsertOneAsync(chatRoom);
            return chatRoom;
        }

        public async Task<ChatRoom?> GetByIdAsync(string id)
        {
            return await _chatRooms.Find(r => r.Id.ToString() == id).FirstOrDefaultAsync();
        }

        public async Task<List<ChatRoom>> GetByUserIdAsync(string userId)
        {
            var participantFilter = Builders<ChatParticipant>.Filter.Eq(p => p.UserId, userId);
            var participantIds = await _participants.Find(participantFilter)
                .Project(p => p.RoomId)
                .ToListAsync();

            if (!participantIds.Any())
                return new List<ChatRoom>();

            var roomFilter = Builders<ChatRoom>.Filter.In(r => r.Id, participantIds);
            return await _chatRooms.Find(roomFilter).ToListAsync();
        }

        public async Task<ChatRoom?> GetPrivateChatRoomAsync(string userId1, string userId2)
        {
            var filter = Builders<ChatRoom>.Filter.And(
                Builders<ChatRoom>.Filter.Eq(r => r.Type, ChatRoomType.Private),
                Builders<ChatRoom>.Filter.ElemMatch(r => r.ParticipantIds, p => p == userId1),
                Builders<ChatRoom>.Filter.ElemMatch(r => r.ParticipantIds, p => p == userId2)
            );
            return await _chatRooms.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<ChatRoom?> GetByEventIdAsync(string eventId)
        {
            return await _chatRooms.Find(r => r.EventId == eventId).FirstOrDefaultAsync();
        }

        public async Task<List<ChatRoom>> GetAllByEventIdAsync(string eventId)
        {
            return await _chatRooms.Find(r => r.EventId == eventId).ToListAsync();
        }

        public async Task<ChatRoom> UpdateAsync(ChatRoom chatRoom)
        {
            var filter = Builders<ChatRoom>.Filter.Eq(r => r.Id, chatRoom.Id);
            await _chatRooms.ReplaceOneAsync(filter, chatRoom);
            return chatRoom;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _chatRooms.DeleteOneAsync(r => r.Id.ToString() == id);
            return result.DeletedCount > 0;
        }

        public async Task<bool> AddParticipantAsync(string roomId, string userId)
        {
            // Fetch user's full name from ChatUser collection
            var chatUser = await _chatUsers.Find(u => u.UserId == userId).FirstOrDefaultAsync();
            string? nickname = chatUser?.FullName;

            var participant = new ChatParticipant
            {
                Id = Guid.NewGuid(),
                RoomId = Guid.Parse(roomId),
                UserId = userId,
                JoinedAt = DateTime.UtcNow,
                Nickname = nickname // Set Nickname to full name
            };
            await _participants.InsertOneAsync(participant);
            var update = Builders<ChatRoom>.Update.AddToSet(r => r.ParticipantIds, userId);
            var result = await _chatRooms.UpdateOneAsync(r => r.Id.ToString() == roomId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> RemoveParticipantAsync(string roomId, string userId)
        {
            var participantResult = await _participants.DeleteOneAsync(p => p.RoomId.ToString() == roomId && p.UserId == userId);
            var update = Builders<ChatRoom>.Update.Pull(r => r.ParticipantIds, userId);
            var roomResult = await _chatRooms.UpdateOneAsync(r => r.Id.ToString() == roomId, update);
            return participantResult.DeletedCount > 0 && roomResult.ModifiedCount > 0;
        }

        public async Task<bool> IsUserInRoomAsync(string roomId, string userId)
        {
            return await _participants.Find(p => p.RoomId.ToString() == roomId && p.UserId == userId).AnyAsync();
        }

        public async Task<List<ChatParticipant>> GetRoomParticipantsAsync(string roomId)
        {
            return await _participants.Find(p => p.RoomId.ToString() == roomId).ToListAsync();
        }

        public async Task<bool> UpdateLastMessageAsync(string roomId, string messageId, DateTime timestamp)
        {
            var update = Builders<ChatRoom>.Update
                .Set(r => r.LastMessageId, Guid.Parse(messageId))
                .Set(r => r.LastMessageAt, timestamp);
            var result = await _chatRooms.UpdateOneAsync(r => r.Id.ToString() == roomId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<List<ChatRoom>> GetAllPrivateRoomsAsync()
        {
            return await _chatRooms.Find(r => r.Type == ChatRoomType.Private).ToListAsync();
        }

        public async Task<List<ChatRoom>> GetAllAsync()
        {
            return await _chatRooms.Find(_ => true).ToListAsync();
        }

        public async Task<int> GetTotalCountAsync()
        {
            var count = await _chatRooms.CountDocumentsAsync(_ => true);
            return (int)count;
        }

        public async Task<int> GetActiveCountAsync()
        {
            // Active rooms are those with recent activity (last message within 30 days)
            var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
            var count = await _chatRooms.CountDocumentsAsync(r => r.LastMessageAt >= thirtyDaysAgo);
            return (int)count;
        }
    }
} 