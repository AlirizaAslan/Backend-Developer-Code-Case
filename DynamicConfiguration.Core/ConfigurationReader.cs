using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Messaging;
using DynamicConfiguration.Core.Repositories;
using Microsoft.Extensions.Logging;


namespace DynamicConfiguration.Core
{
    public interface IConfigurationReader
    {
        T GetValue<T>(string key);
        void Start();
        void Stop();
    }

    public class ConfigurationReader : IConfigurationReader
    {
        private readonly string _applicationName;
        private readonly IConfigurationRepository _repository;
        private readonly IConfigurationCache _cache;
        private readonly IEventBus _eventBus;
        private readonly int _refreshTimerIntervalInMs;
        private Timer? _timer;
        private string v1;
        private IConfigurationRepository object1;
        private IConfigurationCache object2;
        private int v2;
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
        private readonly ILogger<ConfigurationReader>? _logger;

        public ConfigurationReader(
            string applicationName,
            IConfigurationRepository repository,
            IConfigurationCache cache,
            IEventBus eventBus,
            int refreshTimerIntervalInMs,
            ILogger<ConfigurationReader>? logger = null)
        {
            _applicationName = applicationName ?? throw new ArgumentNullException(nameof(applicationName));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _refreshTimerIntervalInMs = refreshTimerIntervalInMs;
            _logger = logger;
        }

        public ConfigurationReader(string v1, IConfigurationRepository object1, IConfigurationCache object2, int v2)
        {
            this.v1 = v1;
            this.object1 = object1;
            this.object2 = object2;
            this.v2 = v2;
        }

        public T GetValue<T>(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("Key cannot be null or empty", nameof(key));
            }

            var configItem = _cache.GetValue(_applicationName, key);
            if (configItem == null)
            {
                throw new KeyNotFoundException($"Configuration key '{key}' not found for application '{_applicationName}'");
            }

            try
            {
                return (T)Convert.ChangeType(configItem.Value, typeof(T));
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to convert configuration value '{configItem.Value}' to type {typeof(T).Name}", ex);
            }
        }

        public void Start()
        {
            if (_timer != null)
            {
                return;
            }

            // Initial load
            RefreshConfigurationAsync().ConfigureAwait(false);

            // Set up timer for periodic refresh
            _timer = new Timer(
                async state => await RefreshConfigurationAsync(),
                null,
                _refreshTimerIntervalInMs,
                _refreshTimerIntervalInMs);
        }

        public void Stop()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private async Task RefreshConfigurationAsync()
        {
            // Use semaphore to prevent concurrent refreshes
            if (!_semaphore.Wait(0))
            {
                _logger?.LogDebug("Configuration refresh already in progress. Skipping.");
                return;
            }

            try
            {
                _logger?.LogDebug("Refreshing configuration for application: {ApplicationName}", _applicationName);

                var items = await _repository.GetByApplicationNameAsync(_applicationName);
                if (items != null)
                {
                    // Only include active items
                    var activeItems = items.Where(i => i.IsActive).ToList();
                    _cache.Set(_applicationName, activeItems);

                    _logger?.LogInformation("Configuration refreshed for application: {ApplicationName}. {Count} items loaded.",
                        _applicationName, activeItems.Count);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error refreshing configuration for application: {ApplicationName}", _applicationName);
            }
            finally
            {
                _semaphore.Release();
            }
        }
    }
}