using Data.Mongo;
using Data.Postgre;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký cấu hình MongoDbSettings
builder.Services.Configure<MongoDbSettings>(
builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

// Đăng ký cấu hình SupabaseSettings (cho Storage)
builder.Services.Configure<SupabaseSettings>(
builder.Configuration.GetSection("Supabase"));

// Đăng ký HttpClient và SupabaseStorageService
builder.Services.AddHttpClient();
builder.Services.AddScoped<SupabaseStorageService>();

// Swagger và Controller
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

var app = builder.Build();

// Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Middleware
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();