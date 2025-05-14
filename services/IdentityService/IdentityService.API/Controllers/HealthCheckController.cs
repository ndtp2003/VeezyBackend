namespace IdentityService.API.Controllers;

using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Data.Mongo;
using IdentityService.Infrastructure.Services;
using System.Text;
using System.Reflection;
using Data.Mongo.Entities;

[Route("api/[controller]")]
[ApiController]
public class HealthCheckController : ControllerBase
{
    private readonly MongoDbContext _context;
    private readonly SupabaseStorageService _supa;
    private readonly IMongoDatabase _database;

    public HealthCheckController(MongoDbContext context, SupabaseStorageService supa)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _supa = supa ?? throw new ArgumentNullException(nameof(supa));
        
        // Get the MongoDB database from the context
        var databaseField = typeof(MongoDbContext).GetField("_database", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("Could not find _database field in MongoDbContext");
            
        _database = (IMongoDatabase)databaseField.GetValue(_context)
            ?? throw new InvalidOperationException("Database instance is null in MongoDbContext");
    }

    #region MongoDB Operations

    /// <summary>
    /// Tests MongoDB connection
    /// </summary>
    [HttpGet("mongo")]
    public async Task<IActionResult> TestMongo()
    {
        try
        {
            // Kiểm tra kết nối MongoDB bằng cách thử lấy danh sách collections
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            return Ok(new { 
                status = "ok", 
                message = "MongoDB connection successful",
                collections = collections,
                count = collections.Count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message });
        }
    }

    /// <summary>
    /// Gets migration status for MongoDB collections
    /// </summary>
    [HttpGet("migration-status")]
    public async Task<IActionResult> GetMigrationStatus()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Get all entity types
            var entityTypes = MongoDatabaseUtils.GetAllEntityTypes();
            
            // Get existing collections
            var existingCollections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            
            // Check which collections exist
            var collectionStatus = entityTypes.Select(t => {
                var collectionName = MongoDatabaseUtils.GetCollectionName(t);
                return new {
                    entityType = t.Name,
                    collectionName = collectionName,
                    exists = existingCollections.Contains(collectionName)
                };
            }).ToList();
            
            // Check schema changes
            var schemaChanges = await MongoDatabaseUtils.CheckSchemaChangesAsync(_database);
            
            return Ok(new { 
                status = "success", 
                mongoConnection = "Connected",
                totalEntities = entityTypes.Count,
                existingCollections = collectionStatus.Count(c => c.exists),
                missingCollections = collectionStatus.Where(c => !c.exists).Select(c => c.collectionName).ToList(),
                schemaChangesNeeded = schemaChanges.Any(),
                schemaChanges = schemaChanges,
                collectionStatus = collectionStatus
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Gets migration history
    /// </summary>
    [HttpGet("migrations")]
    public async Task<IActionResult> GetMigrations()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Kiểm tra xem collection Migrations có tồn tại không
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            if (!collections.Contains("Migrations"))
            {
                return Ok(new { 
                    status = "not-initialized", 
                    message = "Migration collection does not exist. Please create collections first."
                });
            }

            // Get migrations
            var migrations = await MongoDatabaseUtils.GetMigrationsAsync(_database);
            
            return Ok(new { 
                status = "success", 
                migrations = migrations,
                count = migrations.Count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Checks if schema changes are needed
    /// </summary>
    [HttpGet("check-schema")]
    public async Task<IActionResult> CheckSchema()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Kiểm tra xem có collection nào tồn tại không
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            if (collections.Count == 0)
            {
                return Ok(new { 
                    status = "not-initialized", 
                    message = "No collections exist. Please create collections first."
                });
            }

            // Check for schema changes
            var changes = await MongoDatabaseUtils.CheckSchemaChangesAsync(_database);
            
            if (changes.Any())
            {
                return Ok(new { 
                    status = "changes-needed", 
                    message = "Schema changes are needed", 
                    changes = changes 
                });
            }
            
            return Ok(new { 
                status = "up-to-date", 
                message = "Database schema is up to date" 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Creates collections based on entity classes
    /// </summary>
    [HttpGet("create-collections")]
    public async Task<IActionResult> CreateCollections()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Get all entity types
            var entityTypes = MongoDatabaseUtils.GetAllEntityTypes();
            
            // Create collections
            var result = await MongoDatabaseUtils.CreateCollectionsAsync(_database);
            
            // Kiểm tra xem có collection nào được tạo mới không
            if (result.StartsWith("All collections already exist"))
            {
                return Ok(new { 
                    status = "no-changes", 
                    message = result, 
                    collections = entityTypes.Select(t => MongoDatabaseUtils.GetCollectionName(t)).ToList()
                });
            }
            
            return Ok(new { 
                status = "success", 
                message = "Collections created successfully", 
                collections = entityTypes.Select(t => MongoDatabaseUtils.GetCollectionName(t)).ToList(),
                details = result
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Updates schema based on entity classes
    /// </summary>
    [HttpPost("update-schema")]
    public async Task<IActionResult> UpdateSchema([FromBody] UpdateSchemaRequest request)
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Kiểm tra xem có collection nào tồn tại không
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            if (collections.Count == 0)
            {
                return BadRequest(new { 
                    status = "not-initialized", 
                    message = "No collections exist. Please create collections first."
                });
            }

            if (string.IsNullOrEmpty(request.Description))
            {
                request.Description = "Schema update";
            }
            
            // Check for schema changes first
            var changes = await MongoDatabaseUtils.CheckSchemaChangesAsync(_database);
            
            if (!changes.Any())
            {
                return Ok(new { 
                    status = "no-changes", 
                    message = "No schema changes needed" 
                });
            }
            
            // Update schema
            var updatedCollections = await MongoDatabaseUtils.UpdateCollectionsSchemaAsync(_database, request.Description);
            
            return Ok(new { 
                status = "success", 
                message = "Database schema updated successfully", 
                description = request.Description,
                appliedChanges = changes,
                updatedCollections = updatedCollections
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Resets database by dropping and recreating all collections
    /// </summary>
    [HttpPost("reset-database")]
    public async Task<IActionResult> ResetDatabase()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Kiểm tra xem có collection nào tồn tại không
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            if (collections.Count == 0)
            {
                return BadRequest(new { 
                    status = "not-initialized", 
                    message = "No collections exist. Nothing to reset."
                });
            }

            // Reset database
            await MongoDatabaseUtils.ResetDatabaseAsync(_database);
            
            return Ok(new { 
                status = "success", 
                message = "Database reset successfully" 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Resets a specific collection by dropping and recreating it
    /// </summary>
    [HttpPost("reset-collection/{collectionName}")]
    public async Task<IActionResult> ResetCollection(string collectionName)
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Không cho phép reset collection Migrations
            if (collectionName.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { 
                    status = "not-allowed", 
                    message = "Cannot reset Migrations collection as it contains important history data."
                });
            }

            // Reset collection
            bool result = await MongoDatabaseUtils.ResetCollectionAsync(_database, collectionName);
            
            if (result)
            {
                return Ok(new { 
                    status = "success", 
                    message = $"Collection '{collectionName}' reset successfully" 
                });
            }
            else
            {
                return BadRequest(new { 
                    status = "not-found", 
                    message = $"Collection '{collectionName}' does not exist."
                });
            }
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Deletes a specific collection
    /// </summary>
    [HttpDelete("delete-collection/{collectionName}")]
    public async Task<IActionResult> DeleteCollection(string collectionName)
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Không cho phép xóa collection Migrations
            if (collectionName.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { 
                    status = "not-allowed", 
                    message = "Cannot delete Migrations collection as it contains important history data."
                });
            }

            // Delete collection
            bool result = await MongoDatabaseUtils.DeleteCollectionAsync(_database, collectionName);
            
            if (result)
            {
                return Ok(new { 
                    status = "success", 
                    message = $"Collection '{collectionName}' deleted successfully" 
                });
            }
            else
            {
                return BadRequest(new { 
                    status = "not-found", 
                    message = $"Collection '{collectionName}' does not exist."
                });
            }
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    /// <summary>
    /// Deletes all collections
    /// </summary>
    [HttpDelete("delete-all-collections")]
    public async Task<IActionResult> DeleteAllCollections()
    {
        try
        {
            // Kiểm tra kết nối trước
            try
            {
                await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { 
                    status = "fail", 
                    message = "Cannot connect to MongoDB", 
                    error = ex.Message 
                });
            }

            // Kiểm tra xem có collection nào tồn tại không
            var collections = await (await _database.ListCollectionNamesAsync()).ToListAsync();
            var nonMigrationCollections = collections.Where(c => !c.Equals("Migrations", StringComparison.OrdinalIgnoreCase)).ToList();
            
            if (nonMigrationCollections.Count == 0)
            {
                return BadRequest(new { 
                    status = "not-initialized", 
                    message = "No collections exist to delete (excluding Migrations)."
                });
            }

            // Delete all collections
            await MongoDatabaseUtils.DeleteAllCollectionsAsync(_database);
            
            return Ok(new { 
                status = "success", 
                message = "All collections deleted successfully (Migrations collection preserved)" 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { status = "fail", error = ex.Message, stackTrace = ex.StackTrace });
        }
    }

    #endregion

    #region Supabase Operations

    /// <summary>
    /// Uploads an image to Supabase storage
    /// </summary>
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

    #endregion
}

public class UpdateSchemaRequest
{
    public string Description { get; set; } = string.Empty;
}