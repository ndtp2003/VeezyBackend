using Data.Mongo;
using Data.Postgre;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using EventService.Infrastructure;
using IdentityService.Infrastructure.Services;
using NotificationService.Infrastructure.Services;
using NotificationService.Application.Interfaces;
using SharedPref.Hubs;
using AutoMapper;
using EventService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ÄÄƒng kÃ½ cáº¥u hÃ¬nh MongoDbSettings
builder.Services.Configure<MongoDbSettings>(
builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

// ÄÄƒng kÃ½ cáº¥u hÃ¬nh SupabaseSettings (cho Storage)
builder.Services.Configure<SupabaseSettings>(
builder.Configuration.GetSection("Supabase"));

// ÄÄƒng kÃ½ cáº¥u hÃ¬nh EmailSettings
builder.Services.Configure<EventService.Infrastructure.Services.EmailSettings>(
builder.Configuration.GetSection("EmailSettings"));

// ÄÄƒng kÃ½ HttpClient vÃ  SupabaseStorageService
builder.Services.AddHttpClient();
builder.Services.AddScoped<Data.Postgre.SupabaseStorageService>();

// ÄÄƒng kÃ½ AutoMapper
builder.Services.AddAutoMapper(typeof(Program).Assembly, typeof(EventService.Infrastructure.MappingProfile).Assembly);

// ÄÄƒng kÃ½ cáº¥u hÃ¬nh JWT
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() 
    ?? throw new InvalidOperationException("JWT Settings not configured");

// ÄÄƒng kÃ½ JWT Authentication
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

// ÄÄƒng kÃ½ Infrastructure services (includes IFundRepository)
builder.Services.AddInfrastructureServices(builder.Configuration);

// ÄÄƒng kÃ½ external services
builder.Services.AddScoped<INotificationService, NotificationServiceImpl>();
builder.Services.AddScoped<IdentityService.Application.Interfaces.IFollowRepository, IdentityService.Infrastructure.Repositories.FollowRepository>();

// Configure Swagger with OAuth 2.0
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Event Service API", Version = "v1" });
    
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

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", builder =>
    {
        builder.WithOrigins("http://localhost:5173")
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials();
    });
});

builder.Services.AddSignalR();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<NewsHub>("/newsHub");
app.MapHub<CommentHub>("/commentHub");

await app.RunAsync();

