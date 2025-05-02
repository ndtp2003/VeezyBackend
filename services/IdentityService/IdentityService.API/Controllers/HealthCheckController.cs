namespace IdentityService.API.Controllers;
    
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Data.Mongo;

    [Route("api/[controller]")]
    [ApiController]
    public class HealthCheckController : ControllerBase
    {
        private readonly MongoDbContext _context;
        public HealthCheckController(MongoDbContext context)
        {
            _context = context;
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
    }
