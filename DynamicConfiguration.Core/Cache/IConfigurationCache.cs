using DynamicConfiguration.Core.Models;
using System.Collections.Generic;

namespace DynamicConfiguration.Core.Cache
{
    public interface IConfigurationCache
    {
        IEnumerable<ConfigurationItem> Get(string applicationName);
        void Set(string applicationName, IEnumerable<ConfigurationItem> items);
        ConfigurationItem? GetValue(string applicationName, string key);
        void UpdateValue(string applicationName, string key, string value);
        bool ContainsKey(string applicationName, string key);
    }
}