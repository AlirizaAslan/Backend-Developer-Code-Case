using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Models;


namespace DynamicConfiguration.Tests
{
    public class ConfigurationMemoryCacheConcurrencyTests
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
        public void ConfigurationMemoryCache_ConcurrentSetAndGet_ShouldNotCorruptData()
        {
            // Arrange
            var cache = new ConfigurationMemoryCache();
            var applicationName = "TestApp";

            // Act
            Parallel.For(0, 100, i =>
            {
                var items = new List<ConfigurationItem>
                {
                    new ConfigurationItem { Name = $"Key{i}", Value = $"Value{i}", ApplicationName = applicationName, IsActive = true }
                };

                cache.Set(applicationName, items);

                var result = cache.Get(applicationName);
                Assert.NotEmpty(result);
                Assert.Equal($"Key{i}", result.First().Name);
                Assert.Equal($"Value{i}", result.First().Value);
            });

            // Assert
            var finalItems = cache.Get(applicationName);
            Assert.Single(finalItems);
        }
    }
}