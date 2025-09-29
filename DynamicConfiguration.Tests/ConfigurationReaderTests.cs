using DynamicConfiguration.Core;
using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;
using Moq;
using FluentAssertions;

namespace DynamicConfiguration.Tests
{
    public class ConfigurationReaderTests
    {
        [Fact]
        public void Constructor_NullApplicationName_ThrowsArgumentNullException()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();

            // Act & Assert
            Action action = () => new ConfigurationReader(
                null,
                repositoryMock.Object,
                cacheMock.Object,
                1000
            );

            action.Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void GetValue_ValidKey_ReturnsCorrectValue()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();

            var configItem = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "TestValue",
                IsActive = true,
                ApplicationName = "TestApp"
            };

            cacheMock.Setup(c => c.GetValue("TestApp", "TestKey")).Returns(configItem);

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                1000
            );

            // Act
            var result = reader.GetValue<string>("TestKey");

            // Assert
            result.Should().Be("TestValue");
        }

        [Fact]
        public void GetValue_NonExistentKey_ThrowsKeyNotFoundException()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();

            cacheMock.Setup(c => c.GetValue("TestApp", "NonExistentKey")).Returns((ConfigurationItem)null);

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                1000
            );

            // Act & Assert
            Action action = () => reader.GetValue<string>("NonExistentKey");
            action.Should().Throw<KeyNotFoundException>();
        }

        [Fact]
        public void GetValue_WrongType_ThrowsInvalidOperationException()
        {
            // Arrange
            var repositoryMock = new Mock<IConfigurationRepository>();
            var cacheMock = new Mock<IConfigurationCache>();

            var configItem = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "TestValue",
                IsActive = true,
                ApplicationName = "TestApp"
            };

            cacheMock.Setup(c => c.GetValue("TestApp", "TestKey")).Returns(configItem);

            var reader = new ConfigurationReader(
                "TestApp",
                repositoryMock.Object,
                cacheMock.Object,
                1000
            );

            // Act & Assert
            Action action = () => reader.GetValue<int>("TestKey");
            action.Should().Throw<InvalidOperationException>();
        }
    }
}