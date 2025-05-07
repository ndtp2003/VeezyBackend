using MongoDB.Driver;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;
using MongoDB.Bson.Serialization.Attributes;
using Data.Mongo.Entities;

namespace Data.Mongo
{
    public static class MongoDatabaseUtils
    { 
        /// <summary>
        /// Gets all entity types from the Entities namespace
        /// </summary>
        public static List<Type> GetAllEntityTypes()
        {
            var assembly = Assembly.GetAssembly(typeof(Account));
            if (assembly == null)
                throw new InvalidOperationException("Could not find assembly containing Account type");

            return assembly.GetTypes()
                .Where(t => t.Namespace == "Data.Mongo.Entities" && !t.IsAbstract && t.IsClass)
                .ToList();
        }

        /// <summary>
        /// Gets the collection name for an entity type
        /// </summary>
        public static string GetCollectionName(Type entityType)
        {
            // Default to pluralized type name
            string collectionName = entityType.Name + "s";
            
            // Check for BsonCollectionAttribute
            var collectionAttribute = entityType.GetCustomAttribute<BsonCollectionAttribute>();
            if (collectionAttribute != null && !string.IsNullOrEmpty(collectionAttribute.CollectionName))
            {
                collectionName = collectionAttribute.CollectionName;
            }
            
            return collectionName;
        }

        /// <summary>
        /// Creates all collections based on entity types if they don't exist
        /// </summary>
        public static async Task<string> CreateCollectionsAsync(IMongoDatabase database)
        {
            var entityTypes = GetAllEntityTypes();
            var existingCollections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            var createdCollections = new List<string>();
            
            foreach (var entityType in entityTypes)
            {
                string collectionName = GetCollectionName(entityType);
                
                if (!existingCollections.Contains(collectionName))
                {
                    await database.CreateCollectionAsync(collectionName);
                    createdCollections.Add(collectionName);
                }
            }
            
            // Chỉ tạo migration record nếu có collection mới được tạo
            // hoặc nếu collection Migrations chưa tồn tại
            if (createdCollections.Any())
            {
                // Tạo migration record cho việc tạo collection mới
                await CreateMigrationRecordAsync(database, 
                    await GetNextVersionAsync(database), 
                    $"Created collections: {string.Join(", ", createdCollections)}");
                
                return $"Created collections: {string.Join(", ", createdCollections)}";
            }
            else
            {
                // Đảm bảo collection Migrations tồn tại
                if (!existingCollections.Contains("Migrations"))
                {
                    await database.CreateCollectionAsync("Migrations");
                    await CreateMigrationRecordAsync(database, "v0", "Initial migration collection creation");
                    return "Created Migrations collection";
                }
                
                return "All collections already exist. No new collections created.";
            }
        }

        /// <summary>
        /// Checks if the database schema needs to be updated by comparing entity properties with collection fields
        /// </summary>
        public static async Task<List<string>> CheckSchemaChangesAsync(IMongoDatabase database)
        {
            var entityTypes = GetAllEntityTypes();
            var changes = new List<string>();
            
            foreach (var entityType in entityTypes)
            {
                string collectionName = GetCollectionName(entityType);
                
                // Get entity properties
                var entityProperties = entityType.GetProperties()
                    .Where(p => p.GetCustomAttribute<BsonIgnoreAttribute>() == null)
                    .Select(p => 
                    {
                        var bsonElement = p.GetCustomAttribute<BsonElementAttribute>();
                        var bsonId = p.GetCustomAttribute<BsonIdAttribute>();
                        
                        // Nếu thuộc tính có BsonId, nó sẽ được ánh xạ tới _id trong MongoDB
                        if (bsonId != null)
                            return "_id";
                            
                        return bsonElement != null ? bsonElement.ElementName : p.Name;
                    })
                    .ToList();
                
                // Check if collection exists
                var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
                if (!collections.Contains(collectionName))
                {
                    changes.Add($"Collection '{collectionName}' needs to be created");
                    continue;
                }
                
                // Get a sample document to check fields
                var collection = database.GetCollection<BsonDocument>(collectionName);
                var sampleDoc = await collection.Find(new BsonDocument()).FirstOrDefaultAsync();
                
                if (sampleDoc != null)
                {
                    var docFields = sampleDoc.Names.ToList();
                    
                    // Find missing fields in the collection
                    var missingFields = entityProperties.Except(docFields).ToList();
                    if (missingFields.Any())
                    {
                        changes.Add($"Collection '{collectionName}' is missing fields: {string.Join(", ", missingFields)}");
                    }
                }
            }
            
            return changes;
        }

        /// <summary>
        /// Updates collections schema based on entity properties
        /// </summary>
        public static async Task<List<string>> UpdateCollectionsSchemaAsync(IMongoDatabase database, string description)
        {
            var entityTypes = GetAllEntityTypes();
            var updatedCollections = new List<string>();
            
            foreach (var entityType in entityTypes)
            {
                string collectionName = GetCollectionName(entityType);
                
                // Check if collection exists, create if not
                var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
                if (!collections.Contains(collectionName))
                {
                    await database.CreateCollectionAsync(collectionName);
                    updatedCollections.Add($"Created collection '{collectionName}'");
                    continue;
                }
                
                // Get entity properties with BsonElement attributes
                var entityProperties = entityType.GetProperties()
                    .Where(p => p.GetCustomAttribute<BsonIgnoreAttribute>() == null)
                    .Select(p => 
                    {
                        var bsonElement = p.GetCustomAttribute<BsonElementAttribute>();
                        var bsonId = p.GetCustomAttribute<BsonIdAttribute>();
                        
                        return new 
                        { 
                            PropertyName = p.Name,
                            // Nếu thuộc tính có BsonId, nó sẽ được ánh xạ tới _id trong MongoDB
                            FieldName = bsonId != null ? "_id" : (bsonElement != null ? bsonElement.ElementName : p.Name),
                            PropertyType = p.PropertyType
                        };
                    })
                    .ToList();
                
                // Get a sample document to check fields
                var collection = database.GetCollection<BsonDocument>(collectionName);
                var sampleDoc = await collection.Find(new BsonDocument()).FirstOrDefaultAsync();
                
                if (sampleDoc != null)
                {
                    var docFields = sampleDoc.Names.ToList();
                    
                    // Find missing fields in the collection
                    var missingFields = entityProperties
                        .Where(p => !docFields.Contains(p.FieldName))
                        .ToList();
                    
                    // Update documents to add missing fields with default values
                    if (missingFields.Any())
                    {
                        var updates = new List<UpdateDefinition<BsonDocument>>();
                        
                        foreach (var field in missingFields)
                        {
                            // Bỏ qua trường _id vì không thể cập nhật
                            if (field.FieldName == "_id")
                                continue;
                                
                            // Set default value based on type
                            BsonValue defaultValue;
                            
                            if (field.PropertyType == typeof(string))
                                defaultValue = "";
                            else if (field.PropertyType == typeof(int) || field.PropertyType == typeof(long))
                                defaultValue = 0;
                            else if (field.PropertyType == typeof(bool))
                                defaultValue = false;
                            else if (field.PropertyType == typeof(DateTime))
                                defaultValue = DateTime.UtcNow;
                            else if (field.PropertyType == typeof(Guid))
                                defaultValue = Guid.Empty.ToString();
                            else if (field.PropertyType.IsEnum)
                                defaultValue = 0;
                            else
                                defaultValue = BsonNull.Value;
                            
                            updates.Add(Builders<BsonDocument>.Update.Set(field.FieldName, defaultValue));
                        }
                        
                        // Combine all updates
                        if (updates.Any())
                        {
                            var combinedUpdate = Builders<BsonDocument>.Update.Combine(updates);
                            await collection.UpdateManyAsync(new BsonDocument(), combinedUpdate);
                            updatedCollections.Add($"Updated schema for '{collectionName}', added fields: {string.Join(", ", missingFields.Select(f => f.FieldName))}");
                        }
                    }
                }
            }
            
            // Tạo migration record nếu có thay đổi
            if (updatedCollections.Any())
            {
                // Create migration record
                await CreateMigrationRecordAsync(database, await GetNextVersionAsync(database), 
                    string.IsNullOrEmpty(description) ? $"Schema update: {string.Join(", ", updatedCollections)}" : description);
            }
            
            return updatedCollections;
        }

        /// <summary>
        /// Resets all collections by dropping and recreating them, except Migrations collection
        /// </summary>
        public static async Task ResetDatabaseAsync(IMongoDatabase database)
        {
            var entityTypes = GetAllEntityTypes();
            var resetCollections = new List<string>();
            
            foreach (var entityType in entityTypes)
            {
                string collectionName = GetCollectionName(entityType);
                
                // Bỏ qua collection Migrations
                if (collectionName.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
                    continue;
                
                // Drop collection if exists
                var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
                if (collections.Contains(collectionName))
                {
                    await database.DropCollectionAsync(collectionName);
                    resetCollections.Add(collectionName);
                }
                
                // Create collection
                await database.CreateCollectionAsync(collectionName);
            }
            
            // Create migration record
            await CreateMigrationRecordAsync(database, await GetNextVersionAsync(database), 
                $"Database reset: {string.Join(", ", resetCollections)}");
        }
        
        /// <summary>
        /// Resets a specific collection by dropping and recreating it
        /// </summary>
        public static async Task<bool> ResetCollectionAsync(IMongoDatabase database, string collectionName)
        {
            // Không cho phép reset collection Migrations
            if (collectionName.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
                return false;
                
            // Kiểm tra xem collection có tồn tại không
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            if (!collections.Contains(collectionName))
                return false;
                
            // Drop collection
            await database.DropCollectionAsync(collectionName);
            
            // Create collection
            await database.CreateCollectionAsync(collectionName);
            
            // Create migration record
            await CreateMigrationRecordAsync(database, await GetNextVersionAsync(database), 
                $"Reset collection: {collectionName}");
                
            return true;
        }
        
        /// <summary>
        /// Completely deletes a collection and all its contents
        /// </summary>
        public static async Task<bool> DeleteCollectionAsync(IMongoDatabase database, string collectionName)
        {
            // Không cho phép xóa collection Migrations
            if (collectionName.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
                return false;
                
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            if (collections.Contains(collectionName))
            {
                await database.DropCollectionAsync(collectionName);
                
                // Create migration record
                await CreateMigrationRecordAsync(database, await GetNextVersionAsync(database), 
                    $"Deleted collection: {collectionName}");
                    
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Completely deletes all collections and their contents, except Migrations
        /// </summary>
        public static async Task DeleteAllCollectionsAsync(IMongoDatabase database)
        {
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            var deletedCollections = new List<string>();
            
            foreach (var collection in collections)
            {
                // Bỏ qua collection Migrations
                if (collection.Equals("Migrations", StringComparison.OrdinalIgnoreCase))
                    continue;
                    
                await database.DropCollectionAsync(collection);
                deletedCollections.Add(collection);
            }
            
            // Create migration record
            if (deletedCollections.Any())
            {
                await CreateMigrationRecordAsync(database, await GetNextVersionAsync(database), 
                    $"Deleted all collections: {string.Join(", ", deletedCollections)}");
            }
        }
        
        /// <summary>
        /// Creates a migration record
        /// </summary>
        private static async Task CreateMigrationRecordAsync(IMongoDatabase database, string version, string description)
        {
            // Đảm bảo collection Migrations tồn tại
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            if (!collections.Contains("Migrations"))
            {
                await database.CreateCollectionAsync("Migrations");
            }
            
            var migrationCollection = database.GetCollection<Migration>("Migrations");
            
            var migration = new Migration
            {
                MigrationId = Guid.NewGuid(),
                DatabaseVersion = version,
                Description = description,
                DateUpdate = DateTime.UtcNow
            };
            
            await migrationCollection.InsertOneAsync(migration);
        }
        
        /// <summary>
        /// Gets the next version number
        /// </summary>
        private static async Task<string> GetNextVersionAsync(IMongoDatabase database)
        {
            // Đảm bảo collection Migrations tồn tại
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            if (!collections.Contains("Migrations"))
            {
                await database.CreateCollectionAsync("Migrations");
                return "v0";
            }
            
            var migrationCollection = database.GetCollection<Migration>("Migrations");
            
            // Get the latest version
            var latestMigration = await migrationCollection
                .Find(Builders<Migration>.Filter.Empty)
                .SortByDescending(m => m.DateUpdate)
                .FirstOrDefaultAsync();
            
            if (latestMigration == null)
            {
                return "v0";
            }
            
            // Parse the version number
            if (latestMigration.DatabaseVersion.StartsWith("v") && int.TryParse(latestMigration.DatabaseVersion.Substring(1), out int versionNumber))
            {
                return $"v{versionNumber + 1}";
            }
            
            // Default to v1 if parsing fails
            return "v1";
        }
        
        /// <summary>
        /// Gets all migration records
        /// </summary>
        public static async Task<List<Migration>> GetMigrationsAsync(IMongoDatabase database)
        {
            // Đảm bảo collection Migrations tồn tại
            var collections = await (await database.ListCollectionNamesAsync()).ToListAsync();
            if (!collections.Contains("Migrations"))
            {
                await database.CreateCollectionAsync("Migrations");
                
                // Tạo migration record đầu tiên
                await CreateMigrationRecordAsync(database, "v0", "Initial migration collection creation");
            }
            
            var migrationCollection = database.GetCollection<Migration>("Migrations");
            
            return await migrationCollection
                .Find(Builders<Migration>.Filter.Empty)
                .SortByDescending(m => m.DateUpdate)
                .ToListAsync();
        }
    }

    // Custom attribute to specify collection name
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class BsonCollectionAttribute : Attribute
    {
        public string CollectionName { get; }

        public BsonCollectionAttribute(string collectionName)
        {
            CollectionName = collectionName;
        }
    }
}
