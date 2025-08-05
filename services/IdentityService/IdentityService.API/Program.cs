using Data.Mongo;
using IdentityService.API.Middleware;
using IdentityService.Application.Interfaces;
using IdentityService.Infrastructure;
using IdentityService.Infrastructure.Repositories;
using IdentityService.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SharedPref.Hubs;
using System.Text;
using System.Text.Json;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Configure default URLs to accept connections from all interfaces
// Use PORT environment variable for Render deployment
var port = Environment.GetEnvironmentVariable("PORT") ?? "5001";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Configure Kestrel server options for longer timeouts and WebSocket support
builder.Services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(options =>
{
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(5);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
    options.AllowSynchronousIO = false;
});

// Configure SignalR with WebSocket transport
builder.Services.AddSignalR(hubOptions =>
{
    hubOptions.EnableDetailedErrors = true;
    hubOptions.ClientTimeoutInterval = TimeSpan.FromMinutes(5);
    hubOptions.KeepAliveInterval = TimeSpan.FromMinutes(2);
    hubOptions.MaximumReceiveMessageSize = 1024 * 1024; // 1MB
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS with WebSocket support - Allow all origins for frontend and mobile
builder.Services.AddCors(options =>
{
    options.AddPolicy("Cors", policyBuilder =>
    {
        policyBuilder.AllowAnyOrigin()
                   .AllowAnyHeader()
                   .AllowAnyMethod()
                   .AllowCredentials();
    });
});

// Add JWT Authentication
var jwtSection = builder.Configuration.GetSection("JwtSettings");
var secret = Encoding.ASCII.GetBytes(jwtSection["Secret"] ?? throw new InvalidOperationException("JWT Secret not found"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(secret),
        ValidateIssuer = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSection["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = context =>
        {
            var claims = context.Principal?.Claims;
            if (claims != null)
            {
                var subClaim = claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
                if (subClaim != null)
                {
                    context.HttpContext.Items["UserId"] = subClaim.Value;
                }
            }
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// Add MongoDB Context
builder.Services.AddSingleton<MongoDbContext>();

// Add Infrastructure services
builder.Services.AddInfrastructureServices();

// Add HttpClient and SupabaseStorageService
builder.Services.AddHttpClient();
builder.Services.AddScoped<IdentityService.Infrastructure.Services.SupabaseStorageService>();

// Add SignalR
builder.Services.AddSignalR();

// Add Follow services
builder.Services.AddScoped<IFollowRepository, FollowRepository>();
builder.Services.AddScoped<IFollowService, FollowService>();

// Add Notification services
builder.Services.AddScoped<NotificationService.Application.Interfaces.IAdminNotificationService, NotificationService.Infrastructure.Services.AdminNotificationService>();

// Add Online Status services
builder.Services.AddScoped<IOnlineStatusService, OnlineStatusService>();
builder.Services.AddHostedService<OnlineStatusCleanupService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Use CORS
app.UseCors("Cors");

// Use authentication and authorization
app.UseAuthentication();

// Add OnlineStatus middleware to track user activity
app.UseMiddleware<OnlineStatusMiddleware>();

app.UseAuthorization();

// Configure SignalR
app.MapHub<NotificationHub>("/notificationHub");

app.MapControllers();

app.Run();