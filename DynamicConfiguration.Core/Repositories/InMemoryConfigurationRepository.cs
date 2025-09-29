
using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Validation;


namespace DynamicConfiguration.Core.Repositories
{
    public class InMemoryConfigurationRepository : IConfigurationRepository
    {
        private readonly List<ConfigurationItem> _items = new List<ConfigurationItem>();
        private int _nextId = 1;
        private readonly ReaderWriterLockSlim _lock = new ReaderWriterLockSlim();

        public InMemoryConfigurationRepository()
        {
            // Add some sample data
            AddInitialData();
        }

        private void AddInitialData()
        {
            _lock.EnterWriteLock();
            try
            {
                _items.Add(new ConfigurationItem
                {
                    Id = _nextId++,
                    Name = "SiteName",
                    Type = "string",
                    Value = "soty.io",
                    IsActive = true,
                    ApplicationName = "SERVICE-A"
                });

                _items.Add(new ConfigurationItem
                {
                    Id = _nextId++,
                    Name = "IsBasketEnabled",
                    Type = "bool",
                    Value = "true",
                    IsActive = true,
                    ApplicationName = "SERVICE-B"
                });

                _items.Add(new ConfigurationItem
                {
                    Id = _nextId++,
                    Name = "MaxItemCount",
                    Type = "int",
                    Value = "50",
                    IsActive = false,
                    ApplicationName = "SERVICE-A"
                });
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public Task<IEnumerable<ConfigurationItem>> GetByApplicationNameAsync(string applicationName)
        {
            if (string.IsNullOrEmpty(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            _lock.EnterReadLock();
            try
            {
                // Sadece aktif kayıtları döndür
                var items = _items.Where(i => i.ApplicationName == applicationName ).ToList();
                return Task.FromResult<IEnumerable<ConfigurationItem>>(items);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public Task<ConfigurationItem?> GetByIdAsync(int id)
        {
            _lock.EnterReadLock();
            try
            {
                // Sadece aktif kayıtları döndür
                var item = _items.FirstOrDefault(i => i.Id == id);
                return Task.FromResult<ConfigurationItem?>(item);
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public Task<ConfigurationItem> AddAsync(ConfigurationItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));


            _lock.EnterWriteLock();

            // Validasyonu yap
            ConfigurationValidator.Validate(item);

            try
            {
                item.Id = _nextId++;
                _items.Add(item);
                return Task.FromResult(item);
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public Task<ConfigurationItem?> UpdateAsync(ConfigurationItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            _lock.EnterWriteLock();

            // Validasyonu yap
            ConfigurationValidator.Validate(item);
            try
            {
                var existingItem = _items.FirstOrDefault(i => i.Id == item.Id);
                if (existingItem != null)
                {
                    existingItem.Name = item.Name;
                    existingItem.Type = item.Type;
                    existingItem.Value = item.Value;
                    existingItem.IsActive = item.IsActive;
                    existingItem.ApplicationName = item.ApplicationName;
                    return Task.FromResult<ConfigurationItem?>(existingItem);
                }
                return Task.FromResult<ConfigurationItem?>(null);
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public Task<bool> DeleteAsync(int id)
        {
            _lock.EnterWriteLock();
            try
            {
                var item = _items.FirstOrDefault(i => i.Id == id);
                if (item != null)
                {
                    _items.Remove(item);
                    return Task.FromResult(true);
                }
                return Task.FromResult(false);
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }
    }
}