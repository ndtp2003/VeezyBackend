using Data.Mongo.Entities;
using Data.Mongo;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SharedPref.Enums;
using TicketService.Application.Common;
using TicketService.Application.Interfaces;
using TicketService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;

namespace TicketService.Infrastructure.Services;

public class FundService : IFundService
{
    private readonly MongoDbContext _mongoDbContext;
    private readonly ILogger<FundService> _logger;
    private readonly NotificationService.Application.Interfaces.INotificationService _notificationService;
    private readonly IEmailService _emailService;

    public FundService(MongoDbContext mongoDbContext, ILogger<FundService> logger, NotificationService.Application.Interfaces.INotificationService notificationService, IEmailService emailService)
    {
        _mongoDbContext = mongoDbContext;
        _logger = logger;
        _notificationService = notificationService;
        _emailService = emailService;
    }

    public async Task<ApiResponse<EventFund>> CreateEventFundAsync(Guid eventId, Guid eventManagerId, decimal platformFeeRate = 0.01m)
    {
        try
        {
            // Check if fund already exists
            var existingFund = await _mongoDbContext.EventFunds
                .Find(f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (existingFund != null)
            {
                return ApiResponse<EventFund>.Fail("Event fund already exists");
            }

            var eventFund = new EventFund
            {
                FundId = Guid.NewGuid(),
                EventId = eventId,
                EventManagerId = eventManagerId,
                TotalRevenue = 0,
                TotalWithdrawn = 0,
                AvailableBalance = 0,
                PlatformFeeRate = platformFeeRate,
                PlatformFeePaid = 0,
                FundStatus = FundStatus.Active,
                IsWithdrawalEnabled = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.EventFunds.InsertOneAsync(eventFund);
            _logger.LogInformation("Event fund created successfully for EventId: {EventId}", eventId);

            return ApiResponse<EventFund>.Succeed(eventFund);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating event fund for EventId: {EventId}", eventId);
            return ApiResponse<EventFund>.Fail("An error occurred while creating event fund");
        }
    }

    public async Task<ApiResponse<EventFund>> GetEventFundAsync(Guid eventId)
    {
        try
        {
            var eventFund = await _mongoDbContext.EventFunds
                .Find(f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (eventFund == null)
            {
                return ApiResponse<EventFund>.Fail("Event fund not found");
            }

            return ApiResponse<EventFund>.Succeed(eventFund);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving event fund for EventId: {EventId}", eventId);
            return ApiResponse<EventFund>.Fail("An error occurred while retrieving event fund");
        }
    }

    public async Task<ApiResponse<bool>> EnableWithdrawalAsync(Guid eventId)
    {
        try
        {
            var update = Builders<EventFund>.Update
                .Set(f => f.IsWithdrawalEnabled, true)
                .Set(f => f.FundStatus, FundStatus.Completed)
                .Set(f => f.UpdatedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.EventFunds
                .UpdateOneAsync(f => f.EventId == eventId, update);

            if (result.ModifiedCount == 0)
            {
                return ApiResponse<bool>.Fail("Event fund not found or already enabled");
            }

            _logger.LogInformation("Withdrawal enabled for EventId: {EventId}", eventId);
            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enabling withdrawal for EventId: {EventId}", eventId);
            return ApiResponse<bool>.Fail("An error occurred while enabling withdrawal");
        }
    }

    public async Task<ApiResponse<bool>> DisableWithdrawalAsync(Guid eventId)
    {
        try
        {
            var update = Builders<EventFund>.Update
                .Set(f => f.IsWithdrawalEnabled, false)
                .Set(f => f.UpdatedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.EventFunds
                .UpdateOneAsync(f => f.EventId == eventId, update);

            if (result.ModifiedCount == 0)
            {
                return ApiResponse<bool>.Fail("Event fund not found");
            }

            _logger.LogInformation("Withdrawal disabled for EventId: {EventId}", eventId);
            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling withdrawal for EventId: {EventId}", eventId);
            return ApiResponse<bool>.Fail("An error occurred while disabling withdrawal");
        }
    }

    public async Task<ApiResponse<bool>> AddRevenueAsync(Guid eventId, string orderId, decimal amount, Guid customerId, string description)
    {
        using var session = await _mongoDbContext.GetCollection<EventFund>("EventFunds").Database.Client.StartSessionAsync();
        session.StartTransaction();

        try
        {
            // 1. Get event fund
            var eventFund = await _mongoDbContext.EventFunds
                .Find(session, f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (eventFund == null)
            {
                return ApiResponse<bool>.Fail( "Event fund not found");
            }

            // 2. Create fund transaction
            var fundTransaction = new FundTransaction
            {
                TransactionId = Guid.NewGuid(),
                EventId = eventId,
                OrderId = orderId,
                TransactionType = TransactionType.Income,
                Amount = amount,
                TransactionDescription = description,
                RelatedEntityType = TransactionRelatedEntityType.Order,
                RelatedEntityId = orderId,
                TransactionStatus = TransactionStatus.Success,
                InitiatedBy = customerId,
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.FundTransactions.InsertOneAsync(session, fundTransaction);

            // 3. Update event fund balances
            var fee = amount * eventFund.PlatformFeeRate;
            var newTotalRevenue = eventFund.TotalRevenue + amount;
            var newPlatformFeePaid = eventFund.PlatformFeePaid + fee;
            var newAvailableBalance = newTotalRevenue - newPlatformFeePaid - eventFund.TotalWithdrawn - eventFund.PendingWithdrawalAmount;

            var update = Builders<EventFund>.Update
                .Set(f => f.TotalRevenue, newTotalRevenue)
                .Set(f => f.PlatformFeePaid, newPlatformFeePaid)
                .Set(f => f.AvailableBalance, newAvailableBalance)
                .Set(f => f.UpdatedAt, DateTime.UtcNow);

            await _mongoDbContext.EventFunds
                .UpdateOneAsync(session, f => f.EventId == eventId, update);

            await session.CommitTransactionAsync();
            _logger.LogInformation("Revenue added successfully for EventId: {EventId}, Amount: {Amount}", eventId, amount);

            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            await session.AbortTransactionAsync();
            _logger.LogError(ex, "Error adding revenue for EventId: {EventId}, Amount: {Amount}", eventId, amount);
            return ApiResponse<bool>.Fail( "An error occurred while adding revenue");
        }
    }

    public async Task<ApiResponse<bool>> ProcessWithdrawalRequestAsync(Guid eventId, decimal amount, Guid requestedByAccountId, string? notes = null)
    {
        try
        {
            // 1. Convert AccountId to UserId
            var requestingUser = await _mongoDbContext.Users
                .Find(u => u.AccountId == requestedByAccountId.ToString())
                .FirstOrDefaultAsync();

            if (requestingUser == null)
            {
                return ApiResponse<bool>.Fail("User not found");
            }

            var requestedByUserId = requestingUser.UserId;

            // 2. Get event fund and validate
            var eventFund = await _mongoDbContext.EventFunds
                .Find(f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (eventFund == null)
            {
                return ApiResponse<bool>.Fail( "Event fund not found");
            }

            // Tính số dư khả dụng thực sự (đã trừ locked và phí nền tảng)
            var availableForWithdrawal = eventFund.TotalRevenue - eventFund.PlatformFeePaid - eventFund.TotalWithdrawn - eventFund.PendingWithdrawalAmount;
            if (amount > availableForWithdrawal)
            {
                return ApiResponse<bool>.Fail( $"Insufficient balance. Available: {availableForWithdrawal}");
            }

            // 3. Create withdrawal request transaction
            var withdrawalTransaction = new FundTransaction
            {
                TransactionId = Guid.NewGuid(),
                EventId = eventId,
                TransactionType = TransactionType.Payout,
                Amount = amount,
                TransactionDescription = $"Withdrawal request from event manager",
                RelatedEntityType = TransactionRelatedEntityType.Event,
                RelatedEntityId = eventId.ToString(),
                TransactionStatus = TransactionStatus.Pending,
                InitiatedBy = requestedByUserId,
                Notes = notes,
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.FundTransactions.InsertOneAsync(withdrawalTransaction);

            // 3. Update fund withdrawal request timestamp & tăng locked
            var newPendingWithdrawalAmount = eventFund.PendingWithdrawalAmount + amount;
            var newAvailableBalance = eventFund.TotalRevenue - eventFund.PlatformFeePaid - eventFund.TotalWithdrawn - newPendingWithdrawalAmount;
            var update = Builders<EventFund>.Update
                .Set(f => f.WithdrawalRequestedAt, DateTime.UtcNow)
                .Set(f => f.PendingWithdrawalAmount, newPendingWithdrawalAmount)
                .Set(f => f.AvailableBalance, newAvailableBalance)
                .Set(f => f.UpdatedAt, DateTime.UtcNow);

            await _mongoDbContext.EventFunds
                .UpdateOneAsync(f => f.EventId == eventId, update);

            // 4. Send notification
            try
            {
                var eventDetail = await _mongoDbContext.Events
                    .Find(e => e.EventId == eventId)
                    .FirstOrDefaultAsync();

                if (eventDetail != null)
                {
                    await _notificationService.SendWithdrawalRequestNotificationAsync(
                        requestedByUserId.ToString(),
                        eventDetail.EventName,
                        eventId,
                        amount
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending withdrawal request notification for EventId: {EventId}", eventId);
                // Don't fail the main process if notification fails
            }

            _logger.LogInformation("Withdrawal request created for EventId: {EventId}, Amount: {Amount}", eventId, amount);
            return ApiResponse<bool>.Succeed(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing withdrawal request for EventId: {EventId}", eventId);
            return ApiResponse<bool>.Fail( "An error occurred while processing withdrawal request");
        }
    }

            public async Task<ApiResponse<bool>> ApproveWithdrawalAsync(Guid transactionId, Guid approvedByAccountId, string? notes = null)
        {
            try
            {
                // 1. Convert AccountId to UserId
                var approvedByUser = await _mongoDbContext.Users
                    .Find(u => u.AccountId == approvedByAccountId.ToString())
                    .FirstOrDefaultAsync();

                if (approvedByUser == null)
                {
                    return ApiResponse<bool>.Fail("Admin user not found");
                }

                var approvedByUserId = approvedByUser.UserId;

                // 2. Get and validate transaction
                var transaction = await _mongoDbContext.FundTransactions
                    .Find(t => t.TransactionId == transactionId)
                    .FirstOrDefaultAsync();

                if (transaction == null)
                {
                    return ApiResponse<bool>.Fail( "Transaction not found");
                }

                if (transaction.TransactionStatus != TransactionStatus.Pending)
                {
                    return ApiResponse<bool>.Fail( "Transaction is not pending");
                }

                // 3. Update transaction to processing (admin will transfer money manually)
                var transactionUpdate = Builders<FundTransaction>.Update
                    .Set(t => t.TransactionStatus, TransactionStatus.Processing)
                    .Set(t => t.ProcessedBy, approvedByUserId.ToString())
                    .Set(t => t.ProcessedAt, DateTime.UtcNow)
                    .Set(t => t.Notes, notes);

                await _mongoDbContext.FundTransactions
                    .UpdateOneAsync(t => t.TransactionId == transactionId, transactionUpdate);

                // 3. Send notification to event manager about approval
                try
                {
                    var eventDetail = await _mongoDbContext.Events
                        .Find(e => e.EventId == transaction.EventId)
                        .FirstOrDefaultAsync();

                    if (eventDetail != null)
                    {
                        var notification = new Notification
                        {
                            NotificationId = Guid.NewGuid(),
                            UserId = transaction.InitiatedBy.ToString(),
                            NotificationTitle = "Withdrawal Request Approved",
                            NotificationMessage = $"Your withdrawal request for {transaction.Amount:C} VND from event '{eventDetail.EventName}' has been approved. Money will be transferred to your bank account soon.",
                            NotificationType = NotificationType.WithdrawalApproved,
                            IsRead = false,
                            RedirectUrl = $"/events/{transaction.EventId}/fund",
                            CreatedAt = DateTime.UtcNow
                        };

                        await _mongoDbContext.Notifications.InsertOneAsync(notification);

                        // 4. Send email to event manager about approval
                        try
                        {
                            // Get EventManager details - transaction.InitiatedBy is UserId
                            var eventManagerUser = await _mongoDbContext.Users
                                .Find(u => u.UserId == transaction.InitiatedBy)
                                .FirstOrDefaultAsync();

                            if (eventManagerUser != null)
                            {
                                // Get Account details using AccountId from User
                                var eventManagerAccount = await _mongoDbContext.Accounts
                                    .Find(a => a.AccountId.ToString() == eventManagerUser.AccountId)
                                    .FirstOrDefaultAsync();

                                if (eventManagerAccount != null)
                                {
                                    var eventManagerName = eventManagerUser.FullName ?? "Event Manager";
                                    var bankAccount = eventDetail.BankAccount ?? "N/A";
                                    var bankAccountName = eventDetail.BankAccountName ?? "N/A";
                                    var bankName = eventDetail.BankName ?? "N/A";

                                    await _emailService.SendWithdrawalApprovedEmailAsync(
                                        eventManagerAccount.Email,
                                        eventManagerName,
                                        eventDetail.EventName,
                                        transaction.Amount,
                                        bankAccount,
                                        bankAccountName,
                                        bankName
                                    );
                                }
                            }
                        }
                        catch (Exception emailEx)
                        {
                            _logger.LogError(emailEx, "Error sending withdrawal approval email for TransactionId: {TransactionId}", transactionId);
                            // Don't fail the main process if email fails
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending withdrawal approval notification for TransactionId: {TransactionId}", transactionId);
                    // Don't fail the main process if notification fails
                }

                _logger.LogInformation("Withdrawal approved and set to processing for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving withdrawal for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Fail( "An error occurred while approving withdrawal");
            }
        }

        public async Task<ApiResponse<bool>> ConfirmPaymentAsync(Guid transactionId, Guid confirmedByAccountId, string? notes = null)
        {
            using var session = await _mongoDbContext.GetCollection<FundTransaction>("FundTransactions").Database.Client.StartSessionAsync();
            session.StartTransaction();

            try
            {
                // 1. Convert AccountId to UserId
                var confirmedByUser = await _mongoDbContext.Users
                    .Find(u => u.AccountId == confirmedByAccountId.ToString())
                    .FirstOrDefaultAsync();

                if (confirmedByUser == null)
                {
                    return ApiResponse<bool>.Fail("Admin user not found");
                }

                var confirmedByUserId = confirmedByUser.UserId;

                // 2. Get and validate transaction
                var transaction = await _mongoDbContext.FundTransactions
                    .Find(session, t => t.TransactionId == transactionId)
                    .FirstOrDefaultAsync();

                if (transaction == null)
                {
                    return ApiResponse<bool>.Fail( "Transaction not found");
                }

                if (transaction.TransactionStatus != TransactionStatus.Processing)
                {
                    return ApiResponse<bool>.Fail( "Transaction is not in processing state");
                }

                // 3. Update transaction to paid
                var transactionUpdate = Builders<FundTransaction>.Update
                    .Set(t => t.TransactionStatus, TransactionStatus.Paid)
                    .Set(t => t.ProcessedBy, confirmedByUserId.ToString())
                    .Set(t => t.ProcessedAt, DateTime.UtcNow)
                    .Set(t => t.Notes, notes);

                await _mongoDbContext.FundTransactions
                    .UpdateOneAsync(session, t => t.TransactionId == transactionId, transactionUpdate);

                // 3. Update event fund balances NOW (after confirming payment)
                var eventFund = await _mongoDbContext.EventFunds
                    .Find(session, f => f.EventId == transaction.EventId)
                    .FirstOrDefaultAsync();

                if (eventFund != null)
                {
                    var newTotalWithdrawn = eventFund.TotalWithdrawn + transaction.Amount;
                    var newPendingWithdrawalAmount = eventFund.PendingWithdrawalAmount - transaction.Amount;
                    if (newPendingWithdrawalAmount < 0) newPendingWithdrawalAmount = 0;
                    var newAvailableBalance = eventFund.TotalRevenue - eventFund.PlatformFeePaid - newTotalWithdrawn - newPendingWithdrawalAmount;

                    var fundUpdate = Builders<EventFund>.Update
                        .Set(f => f.TotalWithdrawn, newTotalWithdrawn)
                        .Set(f => f.PendingWithdrawalAmount, newPendingWithdrawalAmount)
                        .Set(f => f.AvailableBalance, newAvailableBalance)
                        .Set(f => f.LastWithdrawalAt, DateTime.UtcNow)
                        .Set(f => f.UpdatedAt, DateTime.UtcNow);

                    await _mongoDbContext.EventFunds
                        .UpdateOneAsync(session, f => f.EventId == transaction.EventId, fundUpdate);
                }

                await session.CommitTransactionAsync();

                // 4. Send final notification to event manager
                try
                {
                    var eventDetail = await _mongoDbContext.Events
                        .Find(e => e.EventId == transaction.EventId)
                        .FirstOrDefaultAsync();

                    if (eventDetail != null)
                    {
                        await _notificationService.SendWithdrawalApprovalNotificationAsync(
                            transaction.InitiatedBy.ToString(),
                            eventDetail.EventName,
                            transaction.EventId,
                            transaction.Amount,
                            true, // completed
                            $"Payment completed successfully. {notes}"
                        );
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending payment confirmation notification for TransactionId: {TransactionId}", transactionId);
                    // Don't fail the main process if notification fails
                }

                _logger.LogInformation("Payment confirmed for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                await session.AbortTransactionAsync();
                _logger.LogError(ex, "Error confirming payment for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Fail( "An error occurred while confirming payment");
            }
        }

            public async Task<ApiResponse<bool>> RejectWithdrawalAsync(Guid transactionId, Guid rejectedByAccountId, string reason)
        {
            try
            {
                // 1. Convert AccountId to UserId
                var rejectedByUser = await _mongoDbContext.Users
                    .Find(u => u.AccountId == rejectedByAccountId.ToString())
                    .FirstOrDefaultAsync();

                if (rejectedByUser == null)
                {
                    return ApiResponse<bool>.Fail("Admin user not found");
                }

                var rejectedByUserId = rejectedByUser.UserId;

                // 2. Get and validate transaction
                var transaction = await _mongoDbContext.FundTransactions
                    .Find(t => t.TransactionId == transactionId)
                    .FirstOrDefaultAsync();

                if (transaction == null)
                {
                    return ApiResponse<bool>.Fail( "Transaction not found");
                }

                // Can reject from Pending or Processing state
                if (transaction.TransactionStatus != TransactionStatus.Pending && 
                    transaction.TransactionStatus != TransactionStatus.Processing)
                {
                    return ApiResponse<bool>.Fail( "Transaction cannot be rejected in current state");
                }

                // 3. Update transaction to rejected
                var update = Builders<FundTransaction>.Update
                    .Set(t => t.TransactionStatus, TransactionStatus.Rejected)
                    .Set(t => t.ProcessedBy, rejectedByUserId.ToString())
                    .Set(t => t.ProcessedAt, DateTime.UtcNow)
                    .Set(t => t.Notes, reason);

                var result = await _mongoDbContext.FundTransactions
                    .UpdateOneAsync(t => t.TransactionId == transactionId, update);

                if (result.ModifiedCount == 0)
                {
                    return ApiResponse<bool>.Fail( "Failed to update transaction");
                }

                // Giảm locked và cập nhật lại available balance
                var eventFund = await _mongoDbContext.EventFunds
                    .Find(f => f.EventId == transaction.EventId)
                    .FirstOrDefaultAsync();
                if (eventFund != null)
                {
                    var newPendingWithdrawalAmount = eventFund.PendingWithdrawalAmount - transaction.Amount;
                    if (newPendingWithdrawalAmount < 0) newPendingWithdrawalAmount = 0;
                    var newAvailableBalance = eventFund.TotalRevenue - eventFund.PlatformFeePaid - eventFund.TotalWithdrawn - newPendingWithdrawalAmount;
                    var fundUpdate = Builders<EventFund>.Update
                        .Set(f => f.PendingWithdrawalAmount, newPendingWithdrawalAmount)
                        .Set(f => f.AvailableBalance, newAvailableBalance)
                        .Set(f => f.UpdatedAt, DateTime.UtcNow);
                    await _mongoDbContext.EventFunds
                        .UpdateOneAsync(f => f.EventId == transaction.EventId, fundUpdate);
                }

                // 3. Send notification
                try
                {
                    var eventDetail = await _mongoDbContext.Events
                        .Find(e => e.EventId == transaction.EventId)
                        .FirstOrDefaultAsync();

                    if (eventDetail != null)
                    {
                        await _notificationService.SendWithdrawalApprovalNotificationAsync(
                            transaction.InitiatedBy.ToString(),
                            eventDetail.EventName,
                            transaction.EventId,
                            transaction.Amount,
                            false, // rejected
                            reason
                        );

                        // 4. Send email to event manager about rejection
                        try
                        {
                            // Get EventManager details - transaction.InitiatedBy is UserId
                            var eventManagerUser = await _mongoDbContext.Users
                                .Find(u => u.UserId == transaction.InitiatedBy)
                                .FirstOrDefaultAsync();

                            if (eventManagerUser != null)
                            {
                                // Get Account details using AccountId from User
                                var eventManagerAccount = await _mongoDbContext.Accounts
                                    .Find(a => a.AccountId.ToString() == eventManagerUser.AccountId)
                                    .FirstOrDefaultAsync();

                                if (eventManagerAccount != null)
                                {
                                    var eventManagerName = eventManagerUser.FullName ?? "Event Manager";

                                    await _emailService.SendWithdrawalRejectedEmailAsync(
                                        eventManagerAccount.Email,
                                        eventManagerName,
                                        eventDetail.EventName,
                                        transaction.Amount,
                                        reason
                                    );
                                }
                            }
                        }
                        catch (Exception emailEx)
                        {
                            _logger.LogError(emailEx, "Error sending withdrawal rejection email for TransactionId: {TransactionId}", transactionId);
                            // Don't fail the main process if email fails
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending withdrawal rejection notification for TransactionId: {TransactionId}", transactionId);
                    // Don't fail the main process if notification fails
                }

                _logger.LogInformation("Withdrawal rejected for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting withdrawal for TransactionId: {TransactionId}", transactionId);
                return ApiResponse<bool>.Fail( "An error occurred while rejecting withdrawal");
            }
        }

    public async Task<ApiResponse<decimal>> GetAvailableBalanceAsync(Guid eventId)
    {
        try
        {
            var eventFund = await _mongoDbContext.EventFunds
                .Find(f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (eventFund == null)
            {
                return ApiResponse<decimal>.Fail( "Event fund not found");
            }

            var availableBalance = eventFund.CalculateAvailableForWithdrawal();
            return ApiResponse<decimal>.Succeed(availableBalance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available balance for EventId: {EventId}", eventId);
            return ApiResponse<decimal>.Fail( "An error occurred while getting available balance");
        }
    }

    public async Task<ApiResponse<decimal>> GetTotalRevenueAsync(Guid eventId)
    {
        try
        {
            var eventFund = await _mongoDbContext.EventFunds
                .Find(f => f.EventId == eventId)
                .FirstOrDefaultAsync();

            if (eventFund == null)
            {
                return ApiResponse<decimal>.Fail( "Event fund not found");
            }

            return ApiResponse<decimal>.Succeed(eventFund.TotalRevenue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting total revenue for EventId: {EventId}", eventId);
            return ApiResponse<decimal>.Fail( "An error occurred while getting total revenue");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetFundTransactionsAsync(Guid eventId, PaginationRequestDto pagination)
    {
        try
        {
            var skip = (pagination.PageNumber - 1) * pagination.PageSize;
            var transactions = await _mongoDbContext.FundTransactions
                .Find(t => t.EventId == eventId)
                .SortByDescending(t => t.CreatedAt)
                .Skip(skip)
                .Limit(pagination.PageSize)
                .ToListAsync();
            var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(t => t.EventId == eventId);
            var response = new PaginatedResponseDto<FundTransaction>(transactions, pagination.PageNumber, pagination.PageSize, totalCount);
            return ApiResponse<PaginatedResponseDto<FundTransaction>>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting fund transactions for EventId: {EventId}", eventId);
            return ApiResponse<PaginatedResponseDto<FundTransaction>>.Fail("An error occurred while getting fund transactions");
        }
    }

            public async Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetPendingWithdrawalsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                
                var filter = Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionStatus, TransactionStatus.Pending)
                );
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var response = new PaginatedResponseDto<FundTransaction>(transactions, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<FundTransaction>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending withdrawals");
                return ApiResponse<PaginatedResponseDto<FundTransaction>>.Fail( "An error occurred while getting pending withdrawals");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetPendingWithdrawalsWithDetailsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                
                var filter = Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionStatus, TransactionStatus.Pending)
                );
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
                var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending withdrawals with details");
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail( "An error occurred while getting pending withdrawals with details");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetProcessingWithdrawalsWithDetailsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                
                var filter = Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionStatus, TransactionStatus.Processing)
                );
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
                var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting processing withdrawals with details");
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail( "An error occurred while getting processing withdrawals with details");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetSuccessfulWithdrawalsWithDetailsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                var filter = Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionStatus, TransactionStatus.Paid)
                );
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
                var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting successful withdrawals with details");
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail("An error occurred while getting successful withdrawals with details");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetAllWithdrawalRequestsWithDetailsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                
                var filter = Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout);
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
                var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all withdrawal requests with details");
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail( "An error occurred while getting all withdrawal requests with details");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByUserIdAsync(Guid userId, PaginationRequestDto pagination)
        {
            try
            {
                var skip = (pagination.PageNumber - 1) * pagination.PageSize;
                var filter = Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Eq(t => t.InitiatedBy, userId)
                );
                var transactions = await _mongoDbContext.FundTransactions
                    .Find(filter)
                    .SortByDescending(t => t.CreatedAt)
                    .Skip(skip)
                    .Limit(pagination.PageSize)
                    .ToListAsync();
                var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
                var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
                var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting withdrawals by userId");
                return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail("An error occurred while getting withdrawals by userId");
            }
        }

    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByEventIdAsync(Guid eventId, PaginationRequestDto pagination)
    {
        try
        {
            var skip = (pagination.PageNumber - 1) * pagination.PageSize;
            var filter = Builders<FundTransaction>.Filter.And(
                Builders<FundTransaction>.Filter.Eq(t => t.TransactionType, TransactionType.Payout),
                Builders<FundTransaction>.Filter.Eq(t => t.EventId, eventId)
            );
            var transactions = await _mongoDbContext.FundTransactions
                .Find(filter)
                .SortByDescending(t => t.CreatedAt)
                .Skip(skip)
                .Limit(pagination.PageSize)
                .ToListAsync();
            var totalCount = (int)await _mongoDbContext.FundTransactions.CountDocumentsAsync(filter);
            var withdrawalRequests = await ConvertToWithdrawalRequestDtos(transactions);
            var response = new PaginatedResponseDto<WithdrawalRequestDto>(withdrawalRequests, pagination.PageNumber, pagination.PageSize, totalCount);
            return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting withdrawals by eventId");
            return ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>.Fail("An error occurred while getting withdrawals by eventId");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetFundsByUserIdAsync(Guid userId, PaginationRequestDto pagination)
    {
        try
        {
            var skip = (pagination.PageNumber - 1) * pagination.PageSize;
            var filter = Builders<EventFund>.Filter.Eq(f => f.EventManagerId, userId);
            var funds = await _mongoDbContext.EventFunds
                .Find(filter)
                .SortByDescending(f => f.CreatedAt)
                .Skip(skip)
                .Limit(pagination.PageSize)
                .ToListAsync();
            var totalCount = (int)await _mongoDbContext.EventFunds.CountDocumentsAsync(filter);
            var response = new PaginatedResponseDto<EventFund>(funds, pagination.PageNumber, pagination.PageSize, totalCount);
            return ApiResponse<PaginatedResponseDto<EventFund>>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting funds by userId");
            return ApiResponse<PaginatedResponseDto<EventFund>>.Fail("An error occurred while getting funds by userId");
        }
    }

        private async Task<List<WithdrawalRequestDto>> ConvertToWithdrawalRequestDtos(List<FundTransaction> transactions)
        {
            var withdrawalRequests = new List<WithdrawalRequestDto>();

            foreach (var transaction in transactions)
            {
                // Get event details for bank account
                var eventDetail = await _mongoDbContext.Events
                    .Find(e => e.EventId == transaction.EventId)
                    .FirstOrDefaultAsync();

                // Get initiator user details - transaction.InitiatedBy is UserId
                var initiatorUser = await _mongoDbContext.Users
                    .Find(u => u.UserId == transaction.InitiatedBy)
                    .FirstOrDefaultAsync();

                // Get initiator account details using AccountId from User
                var initiatorAccount = initiatorUser != null 
                    ? await _mongoDbContext.Accounts
                        .Find(a => a.AccountId.ToString() == initiatorUser.AccountId)
                        .FirstOrDefaultAsync()
                    : null;

                // Get processor info if available
                Account? processorAccount = null;
                User? processorUser = null;
                if (transaction.ProcessedBy is not null)
                {
                    processorAccount = await _mongoDbContext.Accounts
                        .Find(a => a.AccountId == Guid.Parse(transaction.ProcessedBy))
                        .FirstOrDefaultAsync();
                    
                    if (processorAccount != null)
                    {
                        processorUser = await _mongoDbContext.Users
                            .Find(u => u.AccountId == processorAccount.AccountId.ToString())
                            .FirstOrDefaultAsync();
                    }
                }

                if (eventDetail != null && initiatorAccount != null)
                {
                    withdrawalRequests.Add(new WithdrawalRequestDto
                    {
                        TransactionId = transaction.TransactionId,
                        EventId = transaction.EventId,
                        EventName = eventDetail.EventName,
                        BankAccount = eventDetail.BankAccount ?? "No bank account provided",
                        BankAccountName = eventDetail.BankAccountName ?? "No bank account name provided",
                        BankName = eventDetail.BankName ?? "No bank name provided",
                        Amount = transaction.Amount,
                        TransactionDescription = transaction.TransactionDescription,
                        TransactionStatus = transaction.TransactionStatus.ToString(),
                        CreatedAt = transaction.CreatedAt,
                        ProcessedAt = transaction.ProcessedAt,
                        InitiatedByAccountId = initiatorAccount.AccountId.ToString(),
                        InitiatedByName = initiatorUser?.FullName ?? "Unknown",
                        ProcessedByName = processorUser?.FullName,
                        Notes = transaction.Notes
                    });
                }
            }

            return withdrawalRequests;
        }

    public async Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetAllEventFundsAsync(PaginationRequestDto pagination)
    {
        try
        {
            var skip = (pagination.PageNumber - 1) * pagination.PageSize;
            var funds = await _mongoDbContext.EventFunds
                .Find(Builders<EventFund>.Filter.Empty)
                .SortByDescending(f => f.CreatedAt)
                .Skip(skip)
                .Limit(pagination.PageSize)
                .ToListAsync();
            var totalCount = (int)await _mongoDbContext.EventFunds.CountDocumentsAsync(Builders<EventFund>.Filter.Empty);
            var response = new PaginatedResponseDto<EventFund>(funds, pagination.PageNumber, pagination.PageSize, totalCount);
            return ApiResponse<PaginatedResponseDto<EventFund>>.Succeed(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all event funds");
            return ApiResponse<PaginatedResponseDto<EventFund>>.Fail( "An error occurred while getting all event funds");
        }
    }

            public async Task<ApiResponse<bool>> UpdatePlatformFeeRateAsync(Guid eventId, decimal newFeeRate)
        {
            try
            {
                // Chỉ cho phép cập nhật về 1%
                if (Math.Abs(newFeeRate - 0.01m) > 0.00001m)
                {
                    newFeeRate = 0.01m;
                }
                var update = Builders<EventFund>.Update
                    .Set(f => f.PlatformFeeRate, newFeeRate)
                    .Set(f => f.UpdatedAt, DateTime.UtcNow);

                var result = await _mongoDbContext.EventFunds
                    .UpdateOneAsync(f => f.EventId == eventId, update);

                if (result.ModifiedCount == 0)
                {
                    return ApiResponse<bool>.Fail( "Event fund not found");
                }

                _logger.LogInformation("Platform fee rate updated for EventId: {EventId}, NewRate: {NewRate}", eventId, newFeeRate);
                return ApiResponse<bool>.Succeed(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating platform fee rate for EventId: {EventId}", eventId);
                return ApiResponse<bool>.Fail( "An error occurred while updating platform fee rate");
            }
        }

        public async Task<ApiResponse<int>> EnableWithdrawalForCompletedEventsAsync()
        {
            try
            {
                // Get all events that have ended but withdrawal is not enabled
                var completedEvents = await _mongoDbContext.Events
                    .Find(e => e.EndAt < DateTime.UtcNow && e.IsApproved == EventTime.Approved && !e.IsCancelled)
                    .ToListAsync();

                var enabledCount = 0;

                foreach (var eventItem in completedEvents)
                {
                    // Check if fund exists and withdrawal is not enabled
                    var fund = await _mongoDbContext.EventFunds
                        .Find(f => f.EventId == eventItem.EventId && !f.IsWithdrawalEnabled)
                        .FirstOrDefaultAsync();

                    if (fund != null)
                    {
                        var update = Builders<EventFund>.Update
                            .Set(f => f.IsWithdrawalEnabled, true)
                            .Set(f => f.FundStatus, FundStatus.Completed)
                            .Set(f => f.UpdatedAt, DateTime.UtcNow);

                        var result = await _mongoDbContext.EventFunds
                            .UpdateOneAsync(f => f.EventId == eventItem.EventId, update);

                        if (result.ModifiedCount > 0)
                        {
                            enabledCount++;
                            _logger.LogInformation("Withdrawal enabled for completed event. EventId: {EventId}, EventName: {EventName}", 
                                eventItem.EventId, eventItem.EventName);
                        }
                    }
                }

                _logger.LogInformation("Auto-enabled withdrawal for {EnabledCount} completed events", enabledCount);
                return ApiResponse<int>.Succeed(enabledCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enabling withdrawal for completed events");
                return ApiResponse<int>.Fail( "An error occurred while enabling withdrawal for completed events");
            }
        }

    public async Task<ApiResponse<PlatformStatisticsDto>> GetPlatformStatisticsAsync()
    {
        try
        {
            var funds = await _mongoDbContext.EventFunds.Find(Builders<EventFund>.Filter.Empty).ToListAsync();
            var stats = new PlatformStatisticsDto
            {
                TotalRevenue = funds.Sum(f => f.TotalRevenue),
                TotalPlatformFee = funds.Sum(f => f.PlatformFeePaid),
                TotalWithdrawn = funds.Sum(f => f.TotalWithdrawn),
                TotalPendingWithdrawal = funds.Sum(f => f.PendingWithdrawalAmount),
                TotalAvailableBalance = funds.Sum(f => f.AvailableBalance)
            };
            return ApiResponse<PlatformStatisticsDto>.Succeed(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting platform statistics");
            return ApiResponse<PlatformStatisticsDto>.Fail("An error occurred while getting platform statistics");
        }
    }
} 
