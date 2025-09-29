using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Events;
using Microsoft.Extensions.Logging;
using DynamicConfiguration.Core.Repositories;

namespace DynamicConfiguration.Core.Listeners
{
    public class ConfigurationUpdateListener
    {
        private readonly IConfigurationCache _cache;
        private readonly IConfigurationRepository _repository;
        private readonly ILogger<ConfigurationUpdateListener> _logger;

        public ConfigurationUpdateListener(
            IConfigurationCache cache,
            IConfigurationRepository repository,
            ILogger<ConfigurationUpdateListener> logger)
        {
            _cache = cache;
            _repository = repository;
            _logger = logger;
        }

        public async Task HandleConfigurationUpdate(ConfigurationUpdatedEvent @event)
        {
            try
            {
                _logger.LogInformation("Configuration update received for {ApplicationName}/{Key}", @event.ApplicationName, @event.Key);

                // Get the latest configuration from repository
                var items = await _repository.GetByApplicationNameAsync(@event.ApplicationName);
                var activeItems = items.Where(i => i.IsActive).ToList();

                // Update cache
                _cache.Set(@event.ApplicationName, activeItems);

                _logger.LogInformation("Cache updated for application: {ApplicationName}", @event.ApplicationName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling configuration update for {ApplicationName}/{Key}", @event.ApplicationName, @event.Key);
            }
        }
    }
}
