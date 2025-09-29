using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Messaging;
using DynamicConfiguration.Core.Repositories;
using Microsoft.Extensions.Logging;
using System;

namespace DynamicConfiguration.Core
{
    public static class ConfigurationReaderFactory
    {
        public static IConfigurationReader Create(
            string applicationName,
            string connectionString,
            int refreshTimerIntervalInMs,
            StorageType storageType = StorageType.InMemory,
            IEventBus? eventBus = null,
            ILogger<ConfigurationReader>? logger = null)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (string.IsNullOrEmpty(connectionString))
                throw new ArgumentNullException(nameof(connectionString));

            if (refreshTimerIntervalInMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(refreshTimerIntervalInMs));

            var cache = new ConfigurationMemoryCache();
            IConfigurationRepository repository = CreateRepository(storageType, connectionString);

            // If no event bus is provided, create a null implementation
            if (eventBus == null)
            {
                eventBus = new NullEventBus();
            }

            return new ConfigurationReader(applicationName, repository, cache, eventBus, refreshTimerIntervalInMs, logger);
        }

        public static IConfigurationRepository CreateRepository(StorageType storageType, string connectionString)
        {
            switch (storageType)
            {
                case StorageType.InMemory:
                    return new InMemoryConfigurationRepository();
                case StorageType.MongoDb:
                    return new MongoDbConfigurationRepository(connectionString);
                case StorageType.Redis:
                    return new RedisConfigurationRepository(connectionString);
                default:
                    throw new ArgumentOutOfRangeException(nameof(storageType), $"Unsupported storage type: {storageType}");
            }
        }
    }

    // Null implementation of IEventBus for when messaging is not needed
    internal class NullEventBus : IEventBus
    {
        public Task PublishAsync<TEvent>(TEvent @event) where TEvent : class
        {
            return Task.CompletedTask;
        }

        public Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class
        {
            return Task.CompletedTask;
        }
    }

    public enum StorageType
    {
        InMemory,
        MongoDb,
        Redis,
        MsSql
    }
}