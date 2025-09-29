
using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;


namespace DynamicConfiguration.Tests
{
    public class RepositoryConcurrencyTests
    {
        [Fact]
        public void InMemoryConfigurationRepository_ConcurrentAccess_ShouldBeThreadSafe()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();
            var applicationName = "TestApp";
            var items = new List<ConfigurationItem>
            {
                new ConfigurationItem { Name = "Key1", Value = "Value1", ApplicationName = applicationName, IsActive = true },
                new ConfigurationItem { Name = "Key2", Value = "Value2", ApplicationName = applicationName, IsActive = true }
            };

            // Başlangıç verilerini ekle
            foreach (var item in items)
            {
                repository.AddAsync(item).Wait();
            }

            // Act
            Parallel.For(0, 1000, i =>
            {
                // Concurrent reads
                var result = repository.GetByApplicationNameAsync(applicationName).Result;
                Assert.NotEmpty(result);

                // Concurrent writes
                var updatedItem = new ConfigurationItem
                {
                    Id = items[0].Id,
                    Name = items[0].Name,
                    Type = items[0].Type,
                    Value = $"UpdatedValue{i}",
                    ApplicationName = items[0].ApplicationName,
                    IsActive = true
                };

                repository.UpdateAsync(updatedItem).Wait();

                // Concurrent contains check
                var contains = repository.GetByIdAsync(items[0].Id).Result != null;
                Assert.True(contains);
            });

            // Assert
            var finalItem = repository.GetByIdAsync(items[0].Id).Result;
            Assert.NotNull(finalItem);
            Assert.StartsWith("UpdatedValue", finalItem.Value);
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_ConcurrentUpdates_ShouldNotCorruptData()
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

            await repository.AddAsync(item);

            // Act
            var tasks = new List<Task>();
            for (int i = 0; i < 100; i++)
            {
                var taskId = i;
                tasks.Add(Task.Run(async () =>
                {
                    var updatedItem = new ConfigurationItem
                    {
                        Id = item.Id,
                        Name = item.Name,
                        Type = item.Type,
                        Value = $"UpdatedValue{taskId}",
                        ApplicationName = item.ApplicationName,
                        IsActive = true
                    };

                    await repository.UpdateAsync(updatedItem);
                }));
            }

            await Task.WhenAll(tasks);

            // Assert
            var finalItem = await repository.GetByIdAsync(item.Id);
            Assert.NotNull(finalItem);
            Assert.StartsWith("UpdatedValue", finalItem.Value);

            // Değerin geçerli olduğundan emin ol
            var valueNumber = finalItem.Value.Replace("UpdatedValue", "");
            Assert.True(int.TryParse(valueNumber, out _), "Value should end with a number");
        }
    }
}