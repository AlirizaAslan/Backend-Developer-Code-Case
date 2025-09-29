using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;
using DynamicConfiguration.Core.Validation;


namespace DynamicConfiguration.Tests
{
    public class RepositoryErrorHandlingTests
    {
        [Fact]
        public async Task InMemoryConfigurationRepository_AddInvalidItem_ShouldThrow()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();
            var invalidItem = new ConfigurationItem
            {
                Name = "", // Boş isim
                Type = "string",
                Value = "TestValue",
                ApplicationName = "TestApp"
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => repository.AddAsync(invalidItem));
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_UpdateInvalidItem_ShouldThrow()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "TestValue",
                ApplicationName = "TestApp",
                IsActive = true
            };

            await repository.AddAsync(item);

            var invalidItem = new ConfigurationItem
            {
                Id = item.Id,
                Name = item.Name,
                Type = "invalid_type", // Geçersiz tip
                Value = "TestValue",
                ApplicationName = item.ApplicationName,
                IsActive = true
            };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => repository.UpdateAsync(invalidItem));
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_GetNonExistentItem_ShouldReturnNull()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();

            // Act
            var result = await repository.GetByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_UpdateNonExistentItem_ShouldReturnNull()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();
            var nonExistentItem = new ConfigurationItem
            {
                Id = 999,
                Name = "NonExistentKey",
                Type = "string",
                Value = "TestValue",
                ApplicationName = "TestApp",
                IsActive = true
            };

            // Act
            var result = await repository.UpdateAsync(nonExistentItem);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_DeleteNonExistentItem_ShouldReturnFalse()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();

            // Act
            var result = await repository.DeleteAsync(999);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task InMemoryConfigurationRepository_GetByApplicationName_ShouldOnlyReturnActiveItems()
        {
            // Arrange
            var repository = new InMemoryConfigurationRepository();

            var activeItem = new ConfigurationItem
            {
                Name = "ActiveKey",
                Type = "string",
                Value = "ActiveValue",
                ApplicationName = "TestApp",
                IsActive = true
            };

            var inactiveItem = new ConfigurationItem
            {
                Name = "InactiveKey",
                Type = "string",
                Value = "InactiveValue",
                ApplicationName = "TestApp",
                IsActive = false
            };

            await repository.AddAsync(activeItem);
            await repository.AddAsync(inactiveItem);

            // Act
            var result = await repository.GetByApplicationNameAsync("TestApp");

            // Assert
            Assert.Single(result);
            Assert.Equal("ActiveKey", result.First().Name);
            Assert.Equal("ActiveValue", result.First().Value);
        }
    }
}