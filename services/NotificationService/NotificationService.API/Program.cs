using Data.Mongo;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using NotificationService.Application.Interfaces;
using NotificationService.Infrastructure.Services;
using IdentityService.Application.Interfaces;
using IdentityService.Infrastructure.Repositories;
using SharedPref.Hubs;
using System.Text;
using Data.Postgre;
using IdentityService.Infrastructure.Services;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// Configure default URLs to accept connections from all interfaces
// Use PORT environment variable for Render deployment
var port = Environment.GetEnvironmentVariable("PORT") ?? "services/NotificationService/NotificationService.API/Program.cs";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Add services to the container.
builder.Services.AddControllers();

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Notification Service API", Version = "v1" });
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

builder.Services.Configure<MongoDbSettings>(
builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

//builder.Services.Configure<SupabaseSettings>(
//builder.Configuration.GetSection("Supabase"));

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT Settings not configured");

// Add MongoDB
//builder.Services.AddSingleton<MongoDbContext>();

// Add SignalR
builder.Services.AddSignalR();

// Add Follow Repository
builder.Services.AddScoped<IFollowRepository, FollowRepository>();

// Add Notification Service
builder.Services.AddScoped<INotificationService, NotificationServiceImpl>(provider =>
    new NotificationServiceImpl(
        provider.GetRequiredService<MongoDbContext>(),
        provider.GetRequiredService<IHubContext<NotificationHub>>(),
        provider.GetRequiredService<IFollowRepository>(),
        provider,
        provider.GetRequiredService<NotificationService.Infrastructure.Services.INotificationEmailService>()
    )
);

// Add Admin Notification Service
builder.Services.AddScoped<IAdminNotificationService, AdminNotificationService>();

// Add Notification Email Service
builder.Services.Configure<NotificationService.Infrastructure.Services.NotificationEmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<NotificationService.Infrastructure.Services.INotificationEmailService, NotificationService.Infrastructure.Services.EmailService>(provider =>
    new NotificationService.Infrastructure.Services.EmailService(
        provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<NotificationService.Infrastructure.Services.NotificationEmailSettings>>(),
        provider.GetRequiredService<MongoDbContext>()
    )
);

// Add JWT Authentication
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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Secret"]!))
        };
        
        // Allow JWT from query string for SignalR
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", builder =>
    {
        builder.WithOrigins("http://localhost:5173", "http://localhost:3000", "http://localhost:8081", "http://localhost:19006",
        "http://192.168.38.5:8081","http://localhost:8081")
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();

