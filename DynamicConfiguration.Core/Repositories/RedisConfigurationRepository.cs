using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
// DynamicConfiguration.Core/Repositories/RedisConfigurationRepository.cs
using DynamicConfiguration.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

using StackExchange.Redis;
using System.Collections.Generic;
using System.Threading.Tasks;
using DynamicConfiguration.Core.Models;

namespace DynamicConfiguration.Core.Repositories
{
    public class RedisConfigurationRepository : IConfigurationRepository
    {
        private readonly ConnectionMultiplexer _redis;
        private readonly IDatabase _db;

        public RedisConfigurationRepository(string connectionString)
        {
            // Redis bağlantı kurulumu
            _redis = ConnectionMultiplexer.Connect(connectionString);
            _db = _redis.GetDatabase();
        }

        public async Task<IEnumerable<ConfigurationItem>> GetByApplicationNameAsync(string applicationName)
        {
            // Belirtilen uygulama adına ait tüm anahtarları bulma
            var keys = _redis.GetServer(_redis.GetEndPoints()[0]).Keys(pattern: $"{applicationName}:*");
            var items = new List<ConfigurationItem>();
            foreach (var key in keys)
            {
                var value = await _db.StringGetAsync(key);
                if (value.HasValue)
                {
                    // JSON'dan C# nesnesine dönüştürme
                    // JSON kütüphanesi (örn. System.Text.Json) kullanmalısınız
                    // items.Add(System.Text.Json.JsonSerializer.Deserialize<ConfigurationItem>(value));
                }
            }
            return items;
        }

        public async Task<ConfigurationItem?> GetByIdAsync(int id)
        {
            // ID ile veri çekme (varsayılan anahtar formatı: "config:1")
            var key = $"config:{id}";
            var value = await _db.StringGetAsync(key);
            if (value.HasValue)
            {
                // JSON'dan nesneye dönüştürme
                // return System.Text.Json.JsonSerializer.Deserialize<ConfigurationItem>(value);
            }
            return null;
        }

        public async Task<ConfigurationItem> AddAsync(ConfigurationItem item)
        {
            // Yeni bir ID atama (gerçek projede daha iyi bir yöntem kullanın)
            // item.Id = new Random().Next(); 

            // Nesneyi JSON'a dönüştürme ve Redis'e ekleme
            // var jsonValue = System.Text.Json.JsonSerializer.Serialize(item);
            // await _db.StringSetAsync($"config:{item.Id}", jsonValue);

            return item;
        }

        public async Task<ConfigurationItem?> UpdateAsync(ConfigurationItem item)
        {
            // Güncelleme işlemi, temelde yeni veriyi eklemeyle aynıdır
            // var jsonValue = System.Text.Json.JsonSerializer.Serialize(item);
            // await _db.StringSetAsync($"config:{item.Id}", jsonValue);
            return item;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            // ID'ye göre anahtarı silme
            var key = $"config:{id}";
            return await _db.KeyDeleteAsync(key);
        }
    }
}