namespace IdentityService.API.Controllers;

using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Data.Mongo;
using Data.Postgre;

[Route("api/[controller]")]
[ApiController]
public class HealthCheckController : ControllerBase
{
    private readonly MongoDbContext _context;
    private readonly SupabaseStorageService _supa;
    public HealthCheckController(MongoDbContext context, SupabaseStorageService supa)
    {
        _context = context;
        _supa = supa;
    }

    [HttpGet("mongo")]
    public async Task<IActionResult> TestMongo()
    {
        try
        {
            var collection = _context.GetCollection<BsonDocument>("accounts");
            var result = await collection.Find(new BsonDocument()).Limit(1).ToListAsync();
            return Ok(new { status = "ok", count = result.Count });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message });
        }
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadImage(IFormFile file, [FromQuery] string bucket = "avatars")
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");
        using var stream = file.OpenReadStream();
        var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);

        try
        {
            var imageUrl = await _supa.UploadImageAsync(stream, fileName, bucket);
            return Ok(new { url = imageUrl });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    } 
}