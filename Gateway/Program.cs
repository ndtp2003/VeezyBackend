using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text;
using System.Text.Json;
using Gateway.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Configure default URLs to accept connections from all interfaces
builder.WebHost.UseUrls("http://0.0.0.0:5000");

// Add Ocelot
builder.Services.AddOcelot();

// Add SignalR
builder.Services.AddSignalR();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Cors", builder =>
    {
        builder.WithOrigins("http://localhost:5173", "http://localhost:3000")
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
    o.RequireHttpsMetadata = false;
    o.SaveToken = true;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtSection["ValidIssuer"],
        ValidAudience = jwtSection["ValidAudience"],
        ValidateIssuerSigningKey = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        RequireExpirationTime = true,
        IssuerSigningKey = new SymmetricSecurityKey(secret),
        RoleClaimType = "roles"
    };

    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var path = context.HttpContext.Request.Path;
            Console.WriteLine($"[JWT] OnMessageReceived - Path: {path}");
            Console.WriteLine($"[JWT] Authorization header: {context.Request.Headers.Authorization}");
            
            if (path.StartsWithSegments("/api/Account/refresh-token"))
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
            Console.WriteLine($"[JWT] Claims: {string.Join(", ", context.Principal?.Claims.Select(c => $"{c.Type}: {c.Value}"))}");
            return Task.CompletedTask;
        }
    };
});

// Add Ocelot configuration
builder.Configuration.SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("Cors");
app.UseAuthentication();
app.UseAuthorization();

// Map SignalR Hub
app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<EventHub>("/eventHub");

// Use Ocelot
await app.UseOcelot();

app.Run(); 