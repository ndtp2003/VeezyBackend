using Data.Mongo;
using Data.Postgre;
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

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Identity Service API", Version = "v1" });
    
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Đăng ký cấu hình MongoDbSettings
builder.Services.Configure<MongoDbSettings>(
builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

// Đăng ký cấu hình SupabaseSettings (cho Storage)
builder.Services.Configure<SupabaseSettings>(
builder.Configuration.GetSection("Supabase"));

// Đăng ký cấu hình JWT
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() 
    ?? throw new InvalidOperationException("JWT Settings not configured");

// Đăng ký cấu hình Email
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", builder =>
    {
        builder.SetIsOriginAllowed(origin => true) // Allow all origins for production deployment
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials();
    });
});

// Đăng ký JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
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
});

// Đăng ký Infrastructure services
builder.Services.AddInfrastructureServices();

// Đăng ký HttpClient và SupabaseStorageService
builder.Services.AddHttpClient();
builder.Services.AddScoped<IdentityService.Infrastructure.Services.SupabaseStorageService>();

// Add SignalR
builder.Services.AddSignalR();

// Add Follow services
builder.Services.AddScoped<IFollowRepository, FollowRepository>();
builder.Services.AddScoped<IFollowService, FollowService>();

// Add Notification services
builder.Services.AddScoped<NotificationService.Application.Interfaces.IAdminNotificationService, NotificationService.Infrastructure.Services.AdminNotificationService>();

// ✅ Add Online Status services
builder.Services.AddScoped<IOnlineStatusService, OnlineStatusService>();
builder.Services.AddHostedService<OnlineStatusCleanupService>();

// ✅ Add Unverified Account Cleanup service
builder.Services.AddHostedService<UnverifiedAccountCleanupService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ✅ TEMPORARY: Add request logging for debugging
app.Use(async (context, next) =>
{
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("🔄 REQUEST: {Method} {Path}", context.Request.Method, context.Request.Path);
    try
    {
        await next();
        logger.LogInformation("✅ RESPONSE: {StatusCode}", context.Response.StatusCode);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "❌ ERROR in request pipeline");
        throw;
    }
});

app.UseRouting();
app.UseCors("AllowFrontend");

app.UseAuthentication();

// ✅ NEW: Add OnlineStatus middleware to track user activity
app.UseMiddleware<OnlineStatusMiddleware>();

app.UseAuthorization();
app.MapControllers();

// Add SignalR hub
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();