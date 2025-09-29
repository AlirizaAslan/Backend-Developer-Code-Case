using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
namespace DynamicConfiguration.Core.Models
{
    public class ConfigurationItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string ApplicationName { get; set; } = string.Empty;
    }
}

