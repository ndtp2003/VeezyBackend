using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using Gateway.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Configure default URLs to accept connections from all interfaces
builder.WebHost.UseUrls("http://0.0.0.0:5000");

// Configure Kestrel server options for longer timeouts
builder.Services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(5);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
});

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

// Use Ocelot
await app.UseOcelot();
// KHÔNG gọi app.Run() nữa, Ocelot sẽ tự chạy server. 
app.Run();