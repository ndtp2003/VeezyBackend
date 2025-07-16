using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Repositories
{
    public class ChatMessageRepository : IChatMessageRepository
    {
        private readonly IMongoCollection<ChatMessage> _messages;

        public ChatMessageRepository(ChatDbContext context)
        {
            _messages = context.ChatMessages;
        }

        public async Task<ChatMessage> CreateAsync(ChatMessage message)
        {
            await _messages.InsertOneAsync(message);
            return message;
        }

        public async Task<ChatMessage?> GetByIdAsync(string id)
        {
            return await _messages.Find(m => m.Id.ToString() == id).FirstOrDefaultAsync();
        }

        public async Task<List<ChatMessage>> GetByRoomIdAsync(string roomId, int skip, int take)
        {
            var filter = Builders<ChatMessage>.Filter.And(
                Builders<ChatMessage>.Filter.Eq(m => m.RoomId.ToString(), roomId),
                Builders<ChatMessage>.Filter.Eq(m => m.IsDeleted, false)
            );
            return await _messages.Find(filter)
                .SortByDescending(m => m.CreatedAt)
                .Skip(skip)
                .Limit(take)
                .ToListAsync();
        }

        public async Task<ChatMessage> UpdateAsync(ChatMessage message)
        {
            var filter = Builders<ChatMessage>.Filter.Eq(m => m.Id, message.Id);
            await _messages.ReplaceOneAsync(filter, message);
            return message;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _messages.DeleteOneAsync(m => m.Id.ToString() == id);
            return result.DeletedCount > 0;
        }

        public async Task<bool> MarkAsReadAsync(string messageId, string userId)
        {
            var update = Builders<ChatMessage>.Update.AddToSet(m => m.ReadByUserIds, userId);
            var result = await _messages.UpdateOneAsync(m => m.Id.ToString() == messageId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> MarkRoomMessagesAsReadAsync(string roomId, string userId)
        {
            var filter = Builders<ChatMessage>.Filter.And(
                Builders<ChatMessage>.Filter.Eq(m => m.RoomId.ToString(), roomId),
                Builders<ChatMessage>.Filter.Not(Builders<ChatMessage>.Filter.AnyEq("ReadByUserIds", userId))
            );
            var update = Builders<ChatMessage>.Update.AddToSet(m => m.ReadByUserIds, userId);
            var result = await _messages.UpdateManyAsync(filter, update);
            return result.ModifiedCount > 0;
        }

        public async Task<List<ChatMessage>> GetUnreadMessagesAsync(string roomId, string userId)
        {
            var filter = Builders<ChatMessage>.Filter.And(
                Builders<ChatMessage>.Filter.Eq(m => m.RoomId.ToString(), roomId),
                Builders<ChatMessage>.Filter.Not(Builders<ChatMessage>.Filter.AnyEq("ReadByUserIds", userId)),
                Builders<ChatMessage>.Filter.Eq(m => m.IsDeleted, false)
            );
            return await _messages.Find(filter).ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(string roomId, string userId)
        {
            var filter = Builders<ChatMessage>.Filter.And(
                Builders<ChatMessage>.Filter.Eq(m => m.RoomId.ToString(), roomId),
                Builders<ChatMessage>.Filter.Ne(m => m.SenderUserId, userId),
                Builders<ChatMessage>.Filter.Not(Builders<ChatMessage>.Filter.AnyEq("ReadByUserIds", userId)),
                Builders<ChatMessage>.Filter.Eq(m => m.IsDeleted, false)
            );

            return (int)await _messages.CountDocumentsAsync(filter);
        }

        public async Task<bool> AddReactionAsync(string messageId, string userId, string reaction)
        {
            var update = Builders<ChatMessage>.Update.AddToSet($"Reactions.{reaction}", userId);
            var result = await _messages.UpdateOneAsync(m => m.Id.ToString() == messageId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> RemoveReactionAsync(string messageId, string userId, string reaction)
        {
            var update = Builders<ChatMessage>.Update.Pull($"Reactions.{reaction}", userId);
            var result = await _messages.UpdateOneAsync(m => m.Id.ToString() == messageId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<List<string>> GetMessageReactionsAsync(string messageId)
        {
            var message = await _messages.Find(m => m.Id.ToString() == messageId).FirstOrDefaultAsync();
            return message?.Reactions.Keys.ToList() ?? new List<string>();
        }

        public async Task<ChatMessage?> GetLastMessageAsync(string roomId)
        {
            var filter = Builders<ChatMessage>.Filter.And(
                Builders<ChatMessage>.Filter.Eq(m => m.RoomId.ToString(), roomId),
                Builders<ChatMessage>.Filter.Eq(m => m.IsDeleted, false)
            );
            return await _messages.Find(filter)
                .SortByDescending(m => m.CreatedAt)
                .FirstOrDefaultAsync();
        }
    }
} 