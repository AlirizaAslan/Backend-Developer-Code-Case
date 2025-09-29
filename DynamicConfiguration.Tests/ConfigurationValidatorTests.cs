using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Validation;

namespace DynamicConfiguration.Tests
{
    public class ConfigurationValidatorTests
    {
        [Fact]
        public void Validate_ValidConfiguration_ShouldNotThrow()
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "TestValue",
                ApplicationName = "TestApp"
            };

            // Act & Assert
            var exception = Record.Exception(() => ConfigurationValidator.Validate(item));
            Assert.Null(exception);
        }

        [Fact]
        public void Validate_NullItem_ShouldThrowArgumentNullException()
        {
            // Arrange, Act & Assert
            Assert.Throws<ArgumentNullException>(() => ConfigurationValidator.Validate(null));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        public void Validate_EmptyName_ShouldThrowArgumentException(string name)
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = name,
                Type = "string",
                Value = "TestValue",
                ApplicationName = "TestApp"
            };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => ConfigurationValidator.Validate(item));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData(null)]
        public void Validate_EmptyApplicationName_ShouldThrowArgumentException(string appName)
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = "string",
                Value = "TestValue",
                ApplicationName = appName
            };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => ConfigurationValidator.Validate(item));
        }

        [Theory]
        [InlineData("invalid")]
        [InlineData("float")]
        [InlineData("long")]
        public void Validate_InvalidType_ShouldThrowArgumentException(string type)
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = type,
                Value = "TestValue",
                ApplicationName = "TestApp"
            };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => ConfigurationValidator.Validate(item));
        }

        [Theory]
        [InlineData("bool", "true")]
        [InlineData("bool", "false")]
        [InlineData("int", "123")]
        [InlineData("int", "-456")]
        [InlineData("double", "123.45")]
        [InlineData("double", "-78.9")]
        [InlineData("decimal", "123.45")]
        [InlineData("decimal", "-78.9")]
        [InlineData("datetime", "2023-05-15")]
        [InlineData("datetime", "2023/05/15 14:30")]
        [InlineData("timespan", "01:30:45")]
        [InlineData("timespan", "1.02:30:45")]
        public void ValidateValue_ValidTypeAndValue_ShouldNotThrow(string type, string value)
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = type,
                Value = value,
                ApplicationName = "TestApp"
            };

            // Act & Assert
            var exception = Record.Exception(() => ConfigurationValidator.ValidateValue(item));
            Assert.Null(exception);
        }

        [Theory]
        [InlineData("bool", "notabool")]
        [InlineData("bool", "123")]
        [InlineData("int", "notanint")]
        [InlineData("int", "123.45")]
        [InlineData("double", "notadouble")]
        [InlineData("double", "abc")]
        [InlineData("decimal", "notadecimal")]
        [InlineData("decimal", "abc")]
        [InlineData("datetime", "notadate")]
        [InlineData("datetime", "2023-13-45")]
        [InlineData("timespan", "notatimespan")]
        [InlineData("timespan", "25:70:90")]
        public void ValidateValue_InvalidTypeAndValue_ShouldThrowArgumentException(string type, string value)
        {
            // Arrange
            var item = new ConfigurationItem
            {
                Name = "TestKey",
                Type = type,
                Value = value,
                ApplicationName = "TestApp"
            };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => ConfigurationValidator.ValidateValue(item));
        }
    }
}