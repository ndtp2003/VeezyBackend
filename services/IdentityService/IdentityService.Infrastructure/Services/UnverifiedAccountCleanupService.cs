using Data.Mongo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SharedPref.Enums;
using Microsoft.Extensions.Configuration;

namespace IdentityService.Infrastructure.Services;

/// <summary>
/// Background service để tự động xóa account và toàn bộ dữ liệu liên quan 
/// nếu account không xác thực email trong 7 ngày
/// </summary>
public class UnverifiedAccountCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<UnverifiedAccountCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval;
    private readonly TimeSpan _verificationTimeout;
    private readonly IConfiguration _configuration;

    public UnverifiedAccountCleanupService(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<UnverifiedAccountCleanupService> logger,
        IConfiguration configuration)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _configuration = configuration;
        _cleanupInterval = TimeSpan.FromHours(1); // Kiểm tra mỗi 1 giờ
        _verificationTimeout = TimeSpan.FromDays(7); // Timeout sau 7 ngày
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("UnverifiedAccountCleanupService started - checking for unverified accounts every {IntervalHours} hour(s)", 
            _cleanupInterval.TotalHours);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupUnverifiedAccountsAsync();
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("UnverifiedAccountCleanupService is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UnverifiedAccountCleanupService");
                
                // Wait a bit before retrying if error occurs
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        _logger.LogInformation("UnverifiedAccountCleanupService stopped");
    }

    private async Task CleanupUnverifiedAccountsAsync()
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var mongoDbContext = scope.ServiceProvider.GetRequiredService<MongoDbContext>();

            // Tìm các account chưa xác thực email và đã tạo từ 7 ngày trước
            var cutoffTime = DateTime.UtcNow.Subtract(_verificationTimeout);
            
            var unverifiedAccountsFilter = Builders<Data.Mongo.Entities.Account>.Filter.And(
                Builders<Data.Mongo.Entities.Account>.Filter.Eq(a => a.IsEmailVerified, false),
                Builders<Data.Mongo.Entities.Account>.Filter.Lt(a => a.CreatedAt, cutoffTime),
                // Chỉ xóa Customer và EventManager, không xóa Admin
                Builders<Data.Mongo.Entities.Account>.Filter.In(a => a.Role, new[] { Role.Customer, Role.EventManager })
            );

            var unverifiedAccounts = await mongoDbContext.Accounts
                .Find(unverifiedAccountsFilter)
                .ToListAsync();

            if (unverifiedAccounts.Count == 0)
            {
                _logger.LogDebug("No unverified accounts found for cleanup");
                return;
            }

            _logger.LogInformation("Found {Count} unverified accounts to cleanup (older than {TimeoutDays} days)", 
                unverifiedAccounts.Count, _verificationTimeout.TotalDays);

            var deletedAccountIds = new List<Guid>();
            var deletedEmails = new List<string>();

            foreach (var account in unverifiedAccounts)
            {
                try
                {
                    await DeleteAccountAndRelatedDataAsync(mongoDbContext, account);
                    deletedAccountIds.Add(account.AccountId);
                    deletedEmails.Add(account.Email);
                    
                    _logger.LogInformation("Successfully deleted unverified account: {Email} (AccountId: {AccountId}, Created: {CreatedAt})", 
                        account.Email, account.AccountId, account.CreatedAt);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete unverified account: {Email} (AccountId: {AccountId})", 
                        account.Email, account.AccountId);
                }
            }

            if (deletedAccountIds.Count > 0)
            {
                _logger.LogInformation("Cleanup completed: Successfully deleted {Count} unverified accounts", deletedAccountIds.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup unverified accounts");
        }
    }

    private async Task DeleteAccountAndRelatedDataAsync(MongoDbContext mongoDbContext, Data.Mongo.Entities.Account account)
    {
        var accountId = account.AccountId;
        var accountIdString = accountId.ToString();

        try
        {
            // 1. Xóa User data
            await mongoDbContext.Users.DeleteOneAsync(u => u.AccountId == accountIdString);
            _logger.LogDebug("Deleted User data for account {AccountId}", accountId);

            // 2. Xóa UserConfig
            await mongoDbContext.UserConfigs.DeleteOneAsync(c => c.UserId == accountIdString);
            _logger.LogDebug("Deleted UserConfig for account {AccountId}", accountId);

            // 3. Xóa AuthSessions
            await mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);
            _logger.LogDebug("Deleted AuthSessions for account {AccountId}", accountId);

            // 4. Xóa Notifications
            await mongoDbContext.Notifications.DeleteManyAsync(n => n.UserId == accountIdString);
            _logger.LogDebug("Deleted Notifications for account {AccountId}", accountId);

            // 5. Xóa VerificationCodes theo email
            await mongoDbContext.VerificationCodes.DeleteManyAsync(v => v.Email == account.Email);
            _logger.LogDebug("Deleted VerificationCodes for email {Email}", account.Email);

            // 6. Xóa dữ liệu trong ChatService
            await CleanupChatServiceDataAsync(mongoDbContext, account);

            // 7. Xóa Account cuối cùng
            await mongoDbContext.Accounts.DeleteOneAsync(a => a.AccountId == accountId);
            _logger.LogDebug("Deleted Account {AccountId}", accountId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting data for account {AccountId}", accountId);
            throw;
        }
    }

    private async Task CleanupChatServiceDataAsync(MongoDbContext mongoDbContext, Data.Mongo.Entities.Account account)
    {
        try
        {
            var accountId = account.AccountId;
            var accountIdString = accountId.ToString();

            // Kết nối đến ChatService database
            var chatConnectionString = _configuration["MongoDbSettings:ConnectionString"];
            var chatClient = new MongoClient(chatConnectionString);
            var chatDatabase = chatClient.GetDatabase("veezychat"); // ChatService database

            // 1. Xóa ChatUser
            var chatUsersCollection = chatDatabase.GetCollection<MongoDB.Bson.BsonDocument>("ChatUsers");
            var chatUserResult = await chatUsersCollection.DeleteManyAsync(
                MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("AccountId", accountIdString));
            _logger.LogDebug("Deleted {Count} ChatUsers for account {AccountId}", chatUserResult.DeletedCount, accountId);

            // Lấy userId để xóa các dữ liệu liên quan khác
            var user = await mongoDbContext.Users.Find(u => u.AccountId == accountIdString).FirstOrDefaultAsync();
            if (user != null)
            {
                var userIdString = user.UserId.ToString();

                // 2. Xóa ChatMessages của user
                var chatMessagesCollection = chatDatabase.GetCollection<MongoDB.Bson.BsonDocument>("ChatMessages");
                var messagesResult = await chatMessagesCollection.DeleteManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("SenderUserId", userIdString));
                _logger.LogDebug("Deleted {Count} ChatMessages for user {UserId}", messagesResult.DeletedCount, userIdString);

                // 3. Xóa ChatParticipants
                var chatParticipantsCollection = chatDatabase.GetCollection<MongoDB.Bson.BsonDocument>("ChatParticipants");
                var participantsResult = await chatParticipantsCollection.DeleteManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("UserId", userIdString));
                _logger.LogDebug("Deleted {Count} ChatParticipants for user {UserId}", participantsResult.DeletedCount, userIdString);

                // 4. Cập nhật ChatRooms - xóa user khỏi ParticipantIds và CoLeaderIds
                var chatRoomsCollection = chatDatabase.GetCollection<MongoDB.Bson.BsonDocument>("ChatRooms");
                
                // Xóa khỏi ParticipantIds
                var pullParticipantUpdate = MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Update
                    .Pull("ParticipantIds", userIdString);
                var participantUpdateResult = await chatRoomsCollection.UpdateManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.AnyEq("ParticipantIds", userIdString),
                    pullParticipantUpdate);
                _logger.LogDebug("Updated {Count} ChatRooms to remove user {UserId} from ParticipantIds", 
                    participantUpdateResult.ModifiedCount, userIdString);

                // Xóa khỏi CoLeaderIds
                var pullCoLeaderUpdate = MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Update
                    .Pull("CoLeaderIds", userIdString);
                var coLeaderUpdateResult = await chatRoomsCollection.UpdateManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.AnyEq("CoLeaderIds", userIdString),
                    pullCoLeaderUpdate);
                _logger.LogDebug("Updated {Count} ChatRooms to remove user {UserId} from CoLeaderIds", 
                    coLeaderUpdateResult.ModifiedCount, userIdString);

                // 5. Xóa ChatRooms được tạo bởi user này
                var createdRoomsResult = await chatRoomsCollection.DeleteManyAsync(
                    MongoDB.Driver.Builders<MongoDB.Bson.BsonDocument>.Filter.Eq("CreatedByUserId", userIdString));
                _logger.LogDebug("Deleted {Count} ChatRooms created by user {UserId}", 
                    createdRoomsResult.DeletedCount, userIdString);
            }

            _logger.LogInformation("Successfully cleaned up ChatService data for account: {AccountId}", accountId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up ChatService data for account {AccountId}", account.AccountId);
            // Không throw để không làm gián đoạn việc xóa các dữ liệu khác
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("UnverifiedAccountCleanupService is stopping");
        await base.StopAsync(stoppingToken);
    }
}
