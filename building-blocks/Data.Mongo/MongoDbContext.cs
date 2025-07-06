using Data.Mongo.Entities;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Data.Mongo;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IOptions<MongoDbSettings> options)
    {
        var client = new MongoClient(options.Value.ConnectionString);
        _database = client.GetDatabase(options.Value.DatabaseName);

        // Initialize collections
        Accounts = _database.GetCollection<Account>("Accounts");
        UserConfigs = _database.GetCollection<UserConfig>("UserConfigs");
        AuthSessions = _database.GetCollection<AuthSession>("AuthSessions");
        Users = _database.GetCollection<User>("Users");
        Events = _database.GetCollection<Event>("Events");
        EventManagers = _database.GetCollection<EventManager>("EventManagers");
        EventCollaborators = _database.GetCollection<EventCollaborator>("EventCollaborators");
        Categories = _database.GetCollection<Category>("Categories");
        Tickets = _database.GetCollection<Ticket>("Tickets");
        TicketOrders = _database.GetCollection<TicketOrder>("TicketOrders");
        TicketOrderItems = _database.GetCollection<TicketOrderItem>("TicketOrderItems");
        TicketsIssued = _database.GetCollection<TicketIssued>("TicketsIssueds");
        Payments = _database.GetCollection<Payment>("Payments");
        CheckInLogs = _database.GetCollection<CheckInLog>("CheckInLogs");
        WishLists = _database.GetCollection<WishList>("WishLists");
        FundTransactions = _database.GetCollection<FundTransaction>("FundTransactions");
        EventFunds = _database.GetCollection<EventFund>("EventFunds");
        Reports = _database.GetCollection<Report>("Reports");
        Attendances = _database.GetCollection<Attendance>("Attendances");
        Feedbacks = _database.GetCollection<Feedback>("Feedbacks");
        EmailLogs = _database.GetCollection<EmailLog>("EmailLogs");
        ChatMessages = _database.GetCollection<ChatMessage>("ChatMessages");
        ChatRooms = _database.GetCollection<ChatRoom>("ChatRooms");
        BackgroundJobs = _database.GetCollection<BackgroundJob>("BackgroundJobs");
        News = _database.GetCollection<News>("News");
        FaceAuthLogs = _database.GetCollection<FaceAuthLog>("FaceAuthLogs");
        Notifications = _database.GetCollection<Notification>("Notifications");
        NotificationBatches = _database.GetCollection<NotificationBatch>("NotificationBatches");
        AdminNotifications = _database.GetCollection<AdminNotification>("AdminNotifications");
        Follows = _database.GetCollection<Follow>("Follows");
        DiscountCodes = _database.GetCollection<DiscountCode>("DiscountCodes");
        Migrations = _database.GetCollection<Migration>("Migrations");
        VerificationCodes = _database.GetCollection<VerificationCode>("VerificationCodes");
        Comments = _database.GetCollection<Comment>("Comments");
        KnowledgeChunks = _database.GetCollection<KnowledgeChunk>("KnowledgeChunks");
    }

    public IMongoCollection<Account> Accounts { get; }
    public IMongoCollection<UserConfig> UserConfigs { get; }
    public IMongoCollection<AuthSession> AuthSessions { get; }
    public IMongoCollection<User> Users { get; }
    public IMongoCollection<Event> Events { get; }
    public IMongoCollection<EventManager> EventManagers { get; }
    public IMongoCollection<EventCollaborator> EventCollaborators { get; }
    public IMongoCollection<Category> Categories { get; }
    public IMongoCollection<Ticket> Tickets { get; }
    public IMongoCollection<TicketOrder> TicketOrders { get; }
    public IMongoCollection<TicketOrderItem> TicketOrderItems { get; }
    public IMongoCollection<TicketIssued> TicketsIssued { get; }
    public IMongoCollection<Payment> Payments { get; }
    public IMongoCollection<CheckInLog> CheckInLogs { get; }
    public IMongoCollection<WishList> WishLists { get; }
    public IMongoCollection<FundTransaction> FundTransactions { get; }
    public IMongoCollection<EventFund> EventFunds { get; }
    public IMongoCollection<Report> Reports { get; }
    public IMongoCollection<Attendance> Attendances { get; }
    public IMongoCollection<Feedback> Feedbacks { get; }
    public IMongoCollection<EmailLog> EmailLogs { get; }
    public IMongoCollection<ChatMessage> ChatMessages { get; }
    public IMongoCollection<ChatRoom> ChatRooms { get; }
    public IMongoCollection<BackgroundJob> BackgroundJobs { get; }
    public IMongoCollection<News> News { get; }
    public IMongoCollection<FaceAuthLog> FaceAuthLogs { get; }
    public IMongoCollection<Notification> Notifications { get; }
    public IMongoCollection<NotificationBatch> NotificationBatches { get; }
    public IMongoCollection<AdminNotification> AdminNotifications { get; }
    public IMongoCollection<Follow> Follows { get; }
    public IMongoCollection<DiscountCode> DiscountCodes { get; }
    public IMongoCollection<Migration> Migrations { get; }
    public IMongoCollection<VerificationCode> VerificationCodes { get; }
    public IMongoCollection<Comment> Comments { get; }
    public IMongoCollection<KnowledgeChunk> KnowledgeChunks { get; }

    public IMongoCollection<T> GetCollection<T>(string collectionName)
    {
        return _database.GetCollection<T>(collectionName);
    }
}
