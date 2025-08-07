using ChatService.Domain.Entities;
using ChatService.Infrastructure;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces; // ✅ Sử dụng interface từ Application layer

namespace ChatService.Infrastructure.Services
{
    public class UserSyncService : IUserSyncService
    {
        private readonly ChatDbContext _chatContext;
        private readonly IMongoClient _mainDbClient;
        private readonly IMongoDatabase _mainDatabase;
        private readonly IHubContext<NotificationHub> _hubContext;

        public UserSyncService(ChatDbContext chatContext, IConfiguration configuration, IHubContext<NotificationHub> hubContext)
        {
            _chatContext = chatContext;
            _hubContext = hubContext;
            
            // Kết nối đến database chính
            var mainConnectionString = configuration["MongoDbSettings:ConnectionString"];
            _mainDbClient = new MongoClient(mainConnectionString);
            _mainDatabase = _mainDbClient.GetDatabase("veezy"); // Database chính
        }

        public async Task<ChatUser?> SyncUserAsync(string userId)
        {
            try
            {
                Console.WriteLine($"[UserSync] Bắt đầu đồng bộ userId={userId}");
                // Lấy thông tin User từ database chính
                var usersCollection = _mainDatabase.GetCollection<BsonDocument>("Users");
                var user = await usersCollection.Find(u => u["_id"].AsString == userId).FirstOrDefaultAsync();
                
                if (user == null)
                {
                    Console.WriteLine($"[UserSync] Không tìm thấy user với _id={userId}");
                    return null;
                }

                // Lấy thông tin Account từ database chính
                var accountsCollection = _mainDatabase.GetCollection<BsonDocument>("Accounts");
                var accountId = user.Contains("accountId") ? user["accountId"].AsString : null;
                if (string.IsNullOrEmpty(accountId))
                {
                    Console.WriteLine($"[UserSync] User {userId} không có accountId");
                    return null;
                }
                Console.WriteLine($"[UserSync] accountId từ user: {accountId} (type: {accountId?.GetType()})");

                // Convert accountId sang Guid để so sánh đúng kiểu
                Guid guidAccountId;
                if (!Guid.TryParse(accountId, out guidAccountId))
                {
                    Console.WriteLine($"[UserSync] accountId không hợp lệ: {accountId}");
                    return null;
                }

                // Log toàn bộ AccountId của account
                var allAccounts = await accountsCollection.Find(_ => true).ToListAsync();
                Console.WriteLine($"[UserSync] Danh sách tất cả AccountId trong Accounts:");
                foreach (var acc in allAccounts)
                {
                    var accId = acc.Contains("AccountId") ? acc["AccountId"].ToString() : "null";
                    Console.WriteLine($"  - AccountId: '{accId}' == '{guidAccountId}' ? {accId == guidAccountId.ToString()}");
                }

                // Truy vấn account theo _id (dùng string)
                var filterAccountId = Builders<BsonDocument>.Filter.Eq("_id", accountId);
                var account = await accountsCollection.Find(filterAccountId).FirstOrDefaultAsync();
                if (account == null)
                {
                    // Thử truy vấn bằng regex nếu không tìm thấy
                    var regexFilter = Builders<BsonDocument>.Filter.Regex("_id", new BsonRegularExpression(accountId, "i"));
                    var accountRegex = await accountsCollection.Find(regexFilter).FirstOrDefaultAsync();
                    if (accountRegex != null)
                    {
                        account = accountRegex;
                        Console.WriteLine($"[UserSync] Tìm thấy account với _id (regex): {accountId}");
                    }
                }
                if (account == null)
                {
                    Console.WriteLine($"[UserSync] Không tìm thấy account với _id={accountId} cho user {userId}");
                    return null;
                }

                // Tạo hoặc cập nhật ChatUser
                var chatUser = new ChatUser
                {
                    Id = Guid.NewGuid(),
                    UserId = user["_id"].AsString, // _id của user
                    AccountId = account["_id"].AsString, // _id của account
                    FullName = user["fullName"].AsString,
                    UserName = user["fullName"].AsString, // Sử dụng FullName làm UserName cho chat
                    Email = account["email"].AsString,
                    Phone = user.Contains("phone") ? user["phone"].AsString : null,
                    AvatarUrl = user.Contains("avatarUrl") ? user["avatarUrl"].AsString : null,
                    Role = account["role"].AsString,
                    IsActive = account["isActive"].AsBoolean,
                    LastSyncedAt = DateTime.UtcNow,
                    SyncSource = "MainDB"
                };

                // Kiểm tra xem user đã tồn tại trong chat database chưa
                var existingUser = await _chatContext.ChatUsers.Find(u => u.UserId == chatUser.UserId).FirstOrDefaultAsync();
                
                if (existingUser != null)
                {
                    // Cập nhật thông tin
                    chatUser.Id = existingUser.Id;
                    chatUser.CreatedAt = existingUser.CreatedAt;
                    chatUser.IsOnline = existingUser.IsOnline;
                    chatUser.LastSeenAt = existingUser.LastSeenAt;
                    chatUser.LastActiveAt = existingUser.LastActiveAt;
                    chatUser.UpdatedAt = DateTime.UtcNow;
                    await _chatContext.ChatUsers.ReplaceOneAsync(u => u.UserId == chatUser.UserId, chatUser);
                }
                else
                {
                    // Tạo mới
                    await _chatContext.ChatUsers.InsertOneAsync(chatUser);

                    // Nếu là admin, tự động thêm vào các phòng chat private giữa user và admin
                    if (chatUser.Role == "Admin")
                    {
                        var chatRooms = await _chatContext.ChatRooms.Find(r => r.Type == ChatRoomType.Private).ToListAsync();
                        foreach (var room in chatRooms)
                        {
                            // Nếu room có ít nhất một admin khác và chưa có admin mới
                            var roomAdmins = await _chatContext.ChatUsers.Find(u => room.ParticipantIds.Contains(u.UserId) && u.Role == "Admin").ToListAsync();
                            if (roomAdmins.Any() && !room.ParticipantIds.Contains(chatUser.UserId))
                            {
                                room.ParticipantIds.Add(chatUser.UserId);
                                await _chatContext.ChatRooms.ReplaceOneAsync(r => r.Id == room.Id, room);
                                // Thêm vào participants collection nếu có
                                var participant = new ChatParticipant
                                {
                                    Id = Guid.NewGuid(),
                                    RoomId = room.Id,
                                    UserId = chatUser.UserId,
                                    JoinedAt = DateTime.UtcNow
                                };
                                await _chatContext.ChatParticipants.InsertOneAsync(participant);
                            }
                        }
                    }
                }

                return chatUser;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error syncing user {userId}: {ex.Message}");
                return null;
            }
        }

        public async Task<ChatUser?> SyncUserByAccountIdAsync(string accountId)
        {
            try
            {
                // Lấy thông tin Account từ database chính
                var accountsCollection = _mainDatabase.GetCollection<BsonDocument>("Accounts");
                // Log toàn bộ AccountId của account
                var allAccounts = await accountsCollection.Find(_ => true).ToListAsync();
                Console.WriteLine($"[UserSync] (ByAccountId) Danh sách tất cả AccountId trong Accounts:");
                foreach (var acc in allAccounts)
                {
                    var accId = acc.Contains("AccountId") ? acc["AccountId"].ToString() : "null";
                    Console.WriteLine($"  - AccountId: '{accId}' == '{accountId}' ? {accId == accountId}");
                }
                var filterAccountId = Builders<BsonDocument>.Filter.Eq("AccountId", accountId);
                var account = await accountsCollection.Find(filterAccountId).FirstOrDefaultAsync();
                if (account == null)
                {
                    // Thử truy vấn bằng regex
                    var regexFilter = Builders<BsonDocument>.Filter.Regex("AccountId", new BsonRegularExpression(accountId, "i"));
                    var accountRegex = await accountsCollection.Find(regexFilter).FirstOrDefaultAsync();
                    if (accountRegex != null)
                    {
                        account = accountRegex;
                        Console.WriteLine($"[UserSync] (ByAccountId) Tìm thấy account với AccountId (regex): {accountId}");
                    }
                }
                if (account == null) {
                    Console.WriteLine($"[UserSync] (ByAccountId) Không tìm thấy account với AccountId={accountId}");
                    return null;
                }
                // Lấy thông tin User từ database chính
                var usersCollection = _mainDatabase.GetCollection<BsonDocument>("Users");
                var user = await usersCollection.Find(u => u["accountId"].AsString == accountId).FirstOrDefaultAsync();
                if (user == null) {
                    Console.WriteLine($"[UserSync] (ByAccountId) Không tìm thấy user với accountId={accountId}");
                    return null;
                }
                var userId = user["_id"].AsString;
                return await SyncUserAsync(userId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error syncing user by accountId {accountId}: {ex.Message}");
                return null;
            }
        }

        public async Task<List<ChatUser>> SyncAllUsersAsync()
        {
            try
            {
                var syncedUsers = new List<ChatUser>();
                
                // Lấy tất cả users từ database chính
                var usersCollection = _mainDatabase.GetCollection<BsonDocument>("Users");
                var users = await usersCollection.Find(_ => true).ToListAsync();
                Console.WriteLine($"[UserSync] Tổng số user lấy được từ DB chính: {users.Count}");
                foreach (var user in users)
                {
                    var userId = user["_id"].AsString;
                    Console.WriteLine($"[UserSync] Đang đồng bộ userId={userId}");
                    var chatUser = await SyncUserAsync(userId);
                    if (chatUser != null)
                    {
                        syncedUsers.Add(chatUser);
                        Console.WriteLine($"[UserSync] Đã đồng bộ userId={userId}");
                    }
                    else
                    {
                        Console.WriteLine($"[UserSync] BỎ QUA userId={userId}");
                    }
                }
                Console.WriteLine($"[UserSync] Tổng số user đồng bộ thành công: {syncedUsers.Count}");
                return syncedUsers;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error syncing all users: {ex.Message}");
                return new List<ChatUser>();
            }
        }

        public async Task<bool> UpdateUserStatusAsync(string userId, bool isOnline, DateTime? lastSeenAt = null)
        {
            try
            {
                var update = Builders<ChatUser>.Update
                    .Set(u => u.IsOnline, isOnline)
                    .Set(u => u.UpdatedAt, DateTime.UtcNow);

                if (lastSeenAt.HasValue)
                {
                    update = update.Set(u => u.LastSeenAt, lastSeenAt.Value);
                }

                if (isOnline)
                {
                    update = update.Set(u => u.LastActiveAt, DateTime.UtcNow);
                }

                var result = await _chatContext.ChatUsers.UpdateOneAsync(u => u.UserId == userId, update);
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating user status {userId}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Update online status theo AccountId - được gọi từ IdentityService
        /// </summary>
        public async Task<bool> UpdateUserOnlineStatusAsync(string accountId, bool isOnline)
        {
            try
            {
                var update = Builders<ChatUser>.Update
                    .Set(u => u.IsOnline, isOnline)
                    .Set(u => u.UpdatedAt, DateTime.UtcNow);

                if (isOnline)
                {
                    update = update.Set(u => u.LastActiveAt, DateTime.UtcNow);
                }
                else
                {
                    update = update.Set(u => u.LastSeenAt, DateTime.UtcNow);
                }

                var result = await _chatContext.ChatUsers.UpdateOneAsync(u => u.AccountId == accountId, update);
                
                if (result.ModifiedCount > 0)
                {
                    Console.WriteLine($"Successfully updated online status for AccountId {accountId} to {isOnline}");
                }
                else
                {
                    Console.WriteLine($"No ChatUser found with AccountId {accountId}");
                }
                
                return result.ModifiedCount > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating online status for AccountId {accountId}: {ex.Message}");
                return false;
            }
        }

        public async Task<ChatUser?> GetChatUserAsync(string userId)
        {
            return await _chatContext.ChatUsers.Find(u => u.UserId == userId).FirstOrDefaultAsync();
        }

        public async Task<ChatUser?> GetChatUserByAccountIdAsync(string accountId)
        {
            return await _chatContext.ChatUsers.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<List<ChatUser>> GetOnlineUsersAsync()
        {
            return await _chatContext.ChatUsers.Find(u => u.IsOnline && u.IsActive).ToListAsync();
        }

        public async Task<List<ChatUser>> GetAllAdminsAsync()
        {
            return await _chatContext.ChatUsers.Find(u => u.Role == "Admin" && u.IsActive).ToListAsync();
        }

        public async Task<bool> DeleteUserAsync(string userId)
        {
            try
            {
                // Xóa user khỏi chat DB
                var result = await _chatContext.ChatUsers.DeleteOneAsync(u => u.UserId == userId);
                if (result.DeletedCount == 0) return false;

                // Xóa toàn bộ tin nhắn của user khỏi ChatMessages
                await _chatContext.ChatMessages.DeleteManyAsync(m => m.SenderUserId == userId);

                // Loại user khỏi tất cả các phòng chat
                var chatRooms = await _chatContext.ChatRooms.Find(r => r.ParticipantIds.Contains(userId)).ToListAsync();
                foreach (var room in chatRooms)
                {
                    room.ParticipantIds.Remove(userId);
                    await _chatContext.ChatRooms.ReplaceOneAsync(r => r.Id == room.Id, room);

                    // Xóa participant record
                    await _chatContext.ChatParticipants.DeleteOneAsync(p => p.RoomId == room.Id && p.UserId == userId);

                    // Nếu là phòng chat private và chỉ còn lại 1 user thì xóa luôn phòng đó
                    if (room.Type == ChatRoomType.Private)
                    {
                        if (room.ParticipantIds.Count <= 1)
                        {
                            await _chatContext.ChatRooms.DeleteOneAsync(r => r.Id == room.Id);
                            await _chatContext.ChatParticipants.DeleteManyAsync(p => p.RoomId == room.Id);
                            // Gửi realtime thông báo xóa phòng
                            await _hubContext.Clients.All.SendAsync("OnChatRoomDeleted", room.Id.ToString());
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting user {userId}: {ex.Message}");
                return false;
            }
        }

        public async Task<List<ChatUser>> GetOnlineUsersForAdminAsync()
        {
            return await GetOnlineUsersAsync();
        }

        public async Task<int> GetTotalUsersCountAsync()
        {
            var count = await _chatContext.ChatUsers.CountDocumentsAsync(_ => true);
            return (int)count;
        }

        public async Task<int> GetOnlineUsersCountAsync()
        {
            var count = await _chatContext.ChatUsers.CountDocumentsAsync(u => u.IsOnline);
            return (int)count;
        }

        public async Task<UserDto?> GetUserByIdAsync(string userId)
        {
            var user = await GetChatUserAsync(userId);
            if (user == null) return null;

            return new UserDto
            {
                Id = user.UserId,
                Username = user.UserName,
                Email = user.Email,
                FullName = user.FullName,
                Avatar = user.AvatarUrl ?? string.Empty,
                IsOnline = user.IsOnline,
                LastSeen = user.LastSeenAt ?? DateTime.UtcNow,
                Roles = new List<string> { user.Role }
            };
        }
    }
} 