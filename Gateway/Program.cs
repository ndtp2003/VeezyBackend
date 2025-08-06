using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.DataProtection;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using Gateway.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Configure URLs from environment or default
if (builder.Environment.IsProduction())
{
    // In production, let the hosting provider set the URLs
    builder.WebHost.UseUrls("http://+:80");
}
else
{
    // Development: use localhost with specific port (HTTP only)
    builder.WebHost.UseUrls("http://0.0.0.0:5000");
}

// Configure Kestrel server options for longer timeouts and WebSocket support
builder.Services.Configure<KestrelServerOptions>(options =>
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

// Configure DataProtection to avoid warning in container
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/tmp/dataprotection-keys"))
    .SetApplicationName("VeezyGateway")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

// Add Ocelot
builder.Services.AddOcelot();

// Add MongoDbContext for MobileNotificationHub
builder.Services.AddSingleton<Data.Mongo.MongoDbContext>();

// Add CORS with WebSocket support
builder.Services.AddCors(options =>
{
    options.AddPolicy("Cors", builder =>
    {
        builder.SetIsOriginAllowed(origin => true) // Allow all origins for production deployment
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
.AddJwtBearer(o =>
{
    o.RequireHttpsMetadata = builder.Environment.IsProduction(); // Enable HTTPS requirement in production
    o.SaveToken = true;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtSection["Issuer"],
        ValidAudience = jwtSection["Audience"],
        ValidateIssuerSigningKey = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        RequireExpirationTime = true,
        IssuerSigningKey = new SymmetricSecurityKey(secret),
        RoleClaimType = ClaimTypes.Role
    };

    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var path = context.HttpContext.Request.Path;
            Console.WriteLine($"[JWT] OnMessageReceived - Path: {path}");
            Console.WriteLine($"[JWT] Authorization header: {context.Request.Headers.Authorization}");
            
            // Handle SignalR authentication
            if (path.StartsWithSegments("/hubs"))
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken))
                {
                    context.Token = accessToken;
                    Console.WriteLine($"[JWT] SignalR token from query: {accessToken}");
                }
                else if (context.Request.Headers.Authorization.Count > 0)
                {
                    var authHeader = context.Request.Headers.Authorization.ToString();
                    if (authHeader.StartsWith("Bearer "))
                    {
                        context.Token = authHeader.Substring("Bearer ".Length);
                        Console.WriteLine($"[JWT] SignalR token from header: {context.Token}");
                    }
                }
            }
            else if (path.StartsWithSegments("/api/Account/refresh-token"))
            {
                context.Token = null;
            }
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"[JWT] Authentication failed - Path: {context.HttpContext.Request.Path}");
            Console.WriteLine($"[JWT] Exception: {context.Exception}");
            
            if (context.Exception is SecurityTokenExpiredException)
            {
                var path = context.HttpContext.Request.Path;
                if (path.StartsWithSegments("/api/Account/refresh-token"))
                {
                    return Task.CompletedTask;
                }

                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                var result = JsonSerializer.Serialize(new
                {
                    message = "Token has expired."
                });
                return context.Response.WriteAsync(result);
            }
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            Console.WriteLine($"[JWT] Token validated - Path: {context.HttpContext.Request.Path}");
            Console.WriteLine($"[JWT] Claims: {string.Join(", ", context.Principal?.Claims?.Select(c => $"{c.Type}: {c.Value}") ?? Enumerable.Empty<string>())}");
            return Task.CompletedTask;
        }
    };
});

// Add Ocelot configuration
builder.Configuration.SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

var app = builder.Build();

// Configure the HTTP request pipeline
// Gateway không cần Swagger UI vì chỉ là proxy
// Swagger UI sẽ có trên từng service riêng lẻ

app.UseRouting();
app.UseCors("Cors");
app.UseAuthentication();
app.UseAuthorization();

// Map SignalR hubs BEFORE Ocelot to avoid routing conflicts
app.MapHub<Gateway.Hubs.NotificationHub>("/notificationHub");
app.MapHub<Gateway.Hubs.EventHub>("/eventHub");
app.MapHub<Gateway.Hubs.MobileNotificationHub>("/hubs/mobile-notifications");

// Use Ocelot AFTER SignalR mapping
await app.UseOcelot();
// KHÔNG gọi app.Run() nữa, Ocelot sẽ tự chạy server. 
app.Run();