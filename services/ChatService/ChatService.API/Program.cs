using ChatService.Infrastructure;
using ChatService.Infrastructure.Repositories;
using ChatService.Infrastructure.Services;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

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

// Configure Chat Database Context
builder.Services.AddSingleton<ChatDbContext>();

// Configure Repositories
builder.Services.AddScoped<IChatRoomRepository, ChatRoomRepository>();
builder.Services.AddScoped<IChatMessageRepository, ChatMessageRepository>();

// Configure Services
builder.Services.AddScoped<IUserSyncService, UserSyncService>();
builder.Services.AddScoped<IChatRoomService, ChatRoomService>();
builder.Services.AddScoped<IChatMessageService, ChatMessageService>();
builder.Services.AddScoped<IAIService, AIService>();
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

// Configure Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Secret"] ?? "your-secret-key"))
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

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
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

app.UseHttpsRedirection();

app.UseCors("AllowSpecificOrigins");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Map SignalR hub with authentication requirement
app.MapHub<ChatService.API.Hubs.ChatHub>("/chatHub").RequireAuthorization();

app.Run();
