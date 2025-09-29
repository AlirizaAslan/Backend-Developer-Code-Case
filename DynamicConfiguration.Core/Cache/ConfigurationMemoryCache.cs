
using DynamicConfiguration.Core.Models;
using System.Collections.Concurrent;




namespace DynamicConfiguration.Core.Cache
{
    public class ConfigurationMemoryCache : IConfigurationCache
    {
        private readonly ConcurrentDictionary<string, Lazy<IEnumerable<ConfigurationItem>>> _cache =
            new ConcurrentDictionary<string, Lazy<IEnumerable<ConfigurationItem>>>();
        private readonly ReaderWriterLockSlim _lock = new ReaderWriterLockSlim();

        public IEnumerable<ConfigurationItem> Get(string applicationName)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            _lock.EnterReadLock();
            try
            {
                if (_cache.TryGetValue(applicationName, out var lazyItems))
                {
                    return lazyItems.Value;
                }
                return Enumerable.Empty<ConfigurationItem>();
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public void Set(string applicationName, IEnumerable<ConfigurationItem> items)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (items == null)
                throw new ArgumentNullException(nameof(items));

            _lock.EnterWriteLock();
            try
            {
                // Create a snapshot of the items to prevent external modifications
                var snapshot = items.ToList();
                _cache.AddOrUpdate(
                    applicationName,
                    new Lazy<IEnumerable<ConfigurationItem>>(() => snapshot, LazyThreadSafetyMode.ExecutionAndPublication),
                    (key, oldValue) => new Lazy<IEnumerable<ConfigurationItem>>(() => snapshot, LazyThreadSafetyMode.ExecutionAndPublication));
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public ConfigurationItem? GetValue(string applicationName, string key)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            _lock.EnterReadLock();
            try
            {
                if (_cache.TryGetValue(applicationName, out var lazyItems))
                {
                    return lazyItems.Value.FirstOrDefault(i => i.Name == key && i.IsActive);
                }
                return null;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public void UpdateValue(string applicationName, string key, string value)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            _lock.EnterWriteLock();
            try
            {
                if (_cache.TryGetValue(applicationName, out var lazyItems))
                {
                    var items = lazyItems.Value.ToList();
                    var item = items.FirstOrDefault(i => i.Name == key);

                    if (item != null)
                    {
                        // Create a new list to ensure thread-safety
                        var newItems = items.Select(i =>
                            i.Name == key ? new ConfigurationItem
                            {
                                Id = i.Id,
                                Name = i.Name,
                                Type = i.Type,
                                Value = value,
                                IsActive = i.IsActive,
                                ApplicationName = i.ApplicationName
                            } : i).ToList();

                        _cache[applicationName] = new Lazy<IEnumerable<ConfigurationItem>>(
                            () => newItems, LazyThreadSafetyMode.ExecutionAndPublication);
                    }
                }
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public bool ContainsKey(string applicationName, string key)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            _lock.EnterReadLock();
            try
            {
                if (_cache.TryGetValue(applicationName, out var lazyItems))
                {
                    return lazyItems.Value.Any(i => i.Name == key && i.IsActive);
                }
                return false;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }
    }
}