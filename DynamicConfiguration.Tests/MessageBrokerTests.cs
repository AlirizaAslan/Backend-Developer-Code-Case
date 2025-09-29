using DynamicConfiguration.Core.Events;
using DynamicConfiguration.Core.Messaging;
using Microsoft.Extensions.Logging;

namespace DynamicConfiguration.Tests
{
    public class MessageBrokerTests
    {
        [Fact]
        public async Task SimpleRabbitMQEventBus_PublishAndSubscribe_ShouldWork()
        {
            // Arrange
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            var logger = loggerFactory.CreateLogger<RabbitMQEventBus>();
            var eventBus = new RabbitMQEventBus(logger, "amqp://admin:password@localhost:5672/");
            var receivedEvent = new TaskCompletionSource<ConfigurationUpdatedEvent>();

            await eventBus.SubscribeAsync<ConfigurationUpdatedEvent>(@event =>
            {
                receivedEvent.SetResult(@event);
                return Task.CompletedTask;
            });

            var testEvent = new ConfigurationUpdatedEvent("TestApp", "TestKey", "TestValue");

            // Act
            await eventBus.PublishAsync(testEvent);

            // Assert
            var result = await receivedEvent.Task.TimeoutAfter(TimeSpan.FromSeconds(5));
            Assert.NotNull(result);
            Assert.Equal(testEvent.ApplicationName, result.ApplicationName);
            Assert.Equal(testEvent.Key, result.Key);
            Assert.Equal(testEvent.NewValue, result.NewValue);
        }
    }

    // Helper extension method
    public static class TaskExtensions
    {
        public static async Task<T> TimeoutAfter<T>(this Task<T> task, TimeSpan timeout)
        {
            using var cts = new CancellationTokenSource(timeout);
            var completedTask = await Task.WhenAny(task, Task.Delay(timeout, cts.Token));

            if (completedTask == task)
            {
                return await task;
            }

            throw new TimeoutException();
        }
    }
}