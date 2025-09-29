using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Validation;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;


namespace DynamicConfiguration.Core.Repositories
{
    public class MongoDbConfigurationRepository : IConfigurationRepository
    {
        private readonly IMongoCollection<ConfigurationItem> _collection;

        public MongoDbConfigurationRepository(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new ArgumentNullException(nameof(connectionString));
            }

            // Register serializers for ConfigurationItem
            BsonClassMap.RegisterClassMap<ConfigurationItem>(cm =>
            {
                cm.AutoMap();
                cm.MapIdMember(c => c.Id);
                cm.MapMember(c => c.IsActive).SetSerializer(new BooleanSerializer(BsonType.Boolean));
            });

            var client = new MongoClient(connectionString);
            var database = client.GetDatabase("DynamicConfiguration");
            _collection = database.GetCollection<ConfigurationItem>("ConfigurationItems");
        }

        public async Task<IEnumerable<ConfigurationItem>> GetByApplicationNameAsync(string applicationName)
        {
            var filter = Builders<ConfigurationItem>.Filter.Eq(c => c.ApplicationName, applicationName);
            var cursor = await _collection.FindAsync(filter);
            return await cursor.ToListAsync();
        }

        public async Task<ConfigurationItem?> GetByIdAsync(int id)
        {
            var filter = Builders<ConfigurationItem>.Filter.Eq(c => c.Id, id);
            var cursor = await _collection.FindAsync(filter);
            return await cursor.FirstOrDefaultAsync();
        }

        public async Task<ConfigurationItem> AddAsync(ConfigurationItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }
            // Validasyonu yap
            ConfigurationValidator.Validate(item);

            // Generate a new ID if not provided
            if (item.Id == 0)
            {
                // Find the max ID and increment by 1
                var maxIdItem = await _collection.Find(new BsonDocument())
                    .Sort(Builders<ConfigurationItem>.Sort.Descending(c => c.Id))
                    .FirstOrDefaultAsync();

                item.Id = maxIdItem?.Id + 1 ?? 1;
            }

            await _collection.InsertOneAsync(item);
            return item;
        }

        public async Task<ConfigurationItem?> UpdateAsync(ConfigurationItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            // Validasyonu yap
            ConfigurationValidator.Validate(item);

            var filter = Builders<ConfigurationItem>.Filter.Eq(c => c.Id, item.Id);
            var result = await _collection.ReplaceOneAsync(filter, item);

            if (result.MatchedCount == 0)
            {
                return null;
            }

            return item;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var filter = Builders<ConfigurationItem>.Filter.Eq(c => c.Id, id);
            var result = await _collection.DeleteOneAsync(filter);
            return result.DeletedCount > 0;
        }
    }
}