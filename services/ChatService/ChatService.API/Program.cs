using ChatService.Infrastructure;
using ChatService.Infrastructure.Repositories;
using ChatService.Infrastructure.Services;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Data.Mongo;
using Data.Postgre;
using IdentityService.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo 
    { 
        Title = "Veezy Chat Service API", 
        Version = "v1",
        Description = "API for chat messaging and AI chatbot integration in Veezy platform",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Veezy Development Team",
            Email = "dev@veezy.com"
        }
    });
    
    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
    
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Authorization: Bearer {token}'",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// Đăng ký cấu hình MongoDbSettings (theo chuẩn chung)
builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

// Đăng ký cấu hình SupabaseSettings (cho Storage nếu cần)
builder.Services.Configure<SupabaseSettings>(
    builder.Configuration.GetSection("Supabase"));

// Configure Chat Database Context
builder.Services.AddSingleton<ChatDbContext>();

// Đăng ký Infrastructure services (theo chuẩn chung)
builder.Services.AddInfrastructureServices(builder.Configuration);

// Configure additional services that are not in Infrastructure
builder.Services.AddScoped<ChatService.Application.Interfaces.IChatNotificationService, ChatService.API.Services.ChatNotificationService>();

// Add HttpClient for NotificationService
builder.Services.AddHttpClient<ChatService.Application.Interfaces.INotificationService, ChatService.Infrastructure.Services.NotificationService>();
builder.Services.AddScoped<ChatService.Application.Interfaces.INotificationService, ChatService.Infrastructure.Services.NotificationService>();

// Add HttpClient for AI Service
builder.Services.AddHttpClient<IAIService, AIService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(200); // 200 seconds timeout for AI requests
});

// Configure Background Services
builder.Services.AddHostedService<UserSyncBackgroundService>();
builder.Services.AddHostedService<EventManagerChatSyncService>();

// Đăng ký cấu hình JWT (theo chuẩn chung)
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() 
    ?? throw new InvalidOperationException("JWT Settings not configured");

// Configure Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = builder.Environment.IsProduction(); // Enable HTTPS requirement in production
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret))
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("JWT");
            logger.LogError(context.Exception, "[JWT][OnAuthenticationFailed] {Message}", context.Exception.Message);
            context.Response.Headers.Append("X-Auth-Error", context.Exception.Message);
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("JWT");
            logger.LogWarning("[JWT][OnChallenge] Error: {Error}, Desc: {Desc}", context.Error, context.ErrorDescription);
            context.Response.Headers.Append("X-Auth-Challenge-Error", context.Error ?? "");
            context.Response.Headers.Append("X-Auth-Challenge-Desc", context.ErrorDescription ?? "");
            return Task.CompletedTask;
        },
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
            {
                context.Token = accessToken;
            }
            
            return Task.CompletedTask;
        }
    };
});

// Configure CORS (theo chuẩn chung - đổi tên policy)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin => true) // Allow all origins for production deployment
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Add SignalR
builder.Services.AddSignalR();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection(); // Enable HTTPS redirect for production
}

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Map SignalR hub with authentication requirement
app.MapHub<ChatService.API.Hubs.ChatHub>("/chatHub").RequireAuthorization();

app.Run();
