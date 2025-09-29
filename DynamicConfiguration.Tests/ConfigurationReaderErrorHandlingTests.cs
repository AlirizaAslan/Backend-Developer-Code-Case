using DynamicConfiguration.Core;
using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Messaging;
using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;
using Moq;

using FluentAssertions;

namespace DynamicConfiguration.Tests
{
    public class ConfigurationReaderErrorHandlingTests
    {
        [Fact]
        public void GetValue_KeyNotFound_ShouldThrowKeyNotFoundException()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();
            var eventBusMock = new Mock<IEventBus>();

            cacheMock.Setup(c => c.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns((ConfigurationItem)null);

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                eventBusMock.Object,
                1000
            );

            // Act & Assert
            Action action = () => reader.GetValue<string>("NonExistentKey");
            action.Should().Throw<KeyNotFoundException>();
        }

        [Fact]
        public void GetValue_InvalidTypeConversion_ShouldThrowInvalidOperationException()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();
            var eventBusMock = new Mock<IEventBus>();

            var configItem = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "NotANumber",
                IsActive = true,
                ApplicationName = "TestApp"
            };

            cacheMock.Setup(c => c.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns(configItem);

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                eventBusMock.Object,
                1000
            );

            // Act & Assert
            Action action = () => reader.GetValue<int>("TestKey");
            action.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public async Task RefreshConfigurationAsync_RepositoryThrowsException_ShouldContinueWithCachedValues()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();
            var eventBusMock = new Mock<IEventBus>();

            var cachedItems = new List<ConfigurationItem>
            {
                new ConfigurationItem { Name = "CachedKey", Value = "CachedValue", IsActive = true, ApplicationName = "TestApp" }
            };

            cacheMock.Setup(c => c.Get(It.IsAny<string>())).Returns(cachedItems);
            cacheMock.Setup(c => c.Set(It.IsAny<string>(), It.IsAny<IEnumerable<ConfigurationItem>>()))
                .Callback<string, IEnumerable<ConfigurationItem>>((app, items) =>
                {
                    // Cache güncellendiğini doğrula
                    Assert.Single(items);
                    Assert.Equal("CachedKey", items.First().Name);
                });

            repositoryMock.Setup(r => r.GetByApplicationNameAsync(It.IsAny<string>()))
                .ThrowsAsync(new Exception("Repository error"));

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                eventBusMock.Object,
                1000
            );

            // Act
            // Private metod olduğu için reflection ile çağırıyoruz
            var refreshMethod = typeof(ConfigurationReader).GetMethod("RefreshConfigurationAsync",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            await (Task)refreshMethod.Invoke(reader, null);

            // Assert
            // Repository hata verse bile cache güncellenmemeli
            cacheMock.Verify(c => c.Set(It.IsAny<string>(), It.IsAny<IEnumerable<ConfigurationItem>>()), Times.Never);
        }
    }
}