using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DynamicConfiguration.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace DynamicConfiguration.Core.Repositories
{
    public interface IConfigurationRepository
    {
        Task<IEnumerable<ConfigurationItem>> GetByApplicationNameAsync(string applicationName);
        Task<ConfigurationItem?> GetByIdAsync(int id);
        Task<ConfigurationItem> AddAsync(ConfigurationItem item);
        Task<ConfigurationItem?> UpdateAsync(ConfigurationItem item);
        Task<bool> DeleteAsync(int id);
    }
}