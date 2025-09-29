using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;

namespace DynamicConfiguration.Tests
{
    public class ConcurrencyTests
    {
        [Fact]
        public void ConfigurationMemoryCache_ConcurrentAccess_ShouldBeThreadSafe()
        {
            // Arrange
            var cache = new ConfigurationMemoryCache();
            var applicationName = "TestApp";
            var items = new List<ConfigurationItem>
            {
                new ConfigurationItem { Name = "Key1", Value = "Value1", ApplicationName = applicationName, IsActive = true },
                new ConfigurationItem { Name = "Key2", Value = "Value2", ApplicationName = applicationName, IsActive = true }
            };

            cache.Set(applicationName, items);

            // Act
            Parallel.For(0, 1000, i =>
            {
                // Concurrent reads
                var result = cache.Get(applicationName);
                Assert.NotEmpty(result);

                // Concurrent writes
                cache.UpdateValue(applicationName, "Key1", $"UpdatedValue{i}");

                // Concurrent contains check
                var contains = cache.ContainsKey(applicationName, "Key1");
                Assert.True(contains);
            });

            // Assert
            var finalValue = cache.GetValue(applicationName, "Key1");
            Assert.NotNull(finalValue);
            Assert.StartsWith("UpdatedValue", finalValue.Value);
        }

        [Fact]
        public void InMemoryConfigurationRepository_ConcurrentUpdates_ShouldBeThreadSafe()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();
            var item = new ConfigurationItem
            {
                Name = "ConcurrentKey",
                Type = "string",
                Value = "InitialValue",
                ApplicationName = "TestApp",
                IsActive = true
            };

            repository.AddAsync(item).Wait();

            // Act
            Parallel.For(0, 100, i =>
            {
                var updatedItem = new ConfigurationItem
                {
                    Id = item.Id,
                    Name = item.Name,
                    Type = item.Type,
                    Value = $"UpdatedValue{i}",
                    ApplicationName = item.ApplicationName,
                    IsActive = true
                };

                repository.UpdateAsync(updatedItem).Wait();
            });

            // Assert
            var finalItem = repository.GetByIdAsync(item.Id).Result;
            Assert.NotNull(finalItem);
            Assert.StartsWith("UpdatedValue", finalItem.Value);
        }
    }
}