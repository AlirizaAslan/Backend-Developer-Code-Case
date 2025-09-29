// DynamicConfiguration.Core/Validation/ConfigurationValidator.cs
using DynamicConfiguration.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DynamicConfiguration.Core.Validation
{
    public static class ConfigurationValidator
    {
        private static readonly HashSet<string> ValidTypes = new HashSet<string>
        {
            "string", "bool", "int", "double", "decimal", "datetime", "timespan"
        };

        public static void Validate(ConfigurationItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (string.IsNullOrWhiteSpace(item.Name))
                throw new ArgumentException("Configuration name cannot be empty.", nameof(item.Name));

            if (string.IsNullOrWhiteSpace(item.ApplicationName))
                throw new ArgumentException("Application name cannot be empty.", nameof(item.ApplicationName));

            if (!ValidTypes.Contains(item.Type.ToLower()))
                throw new ArgumentException($"Invalid configuration type: {item.Type}. Valid types are: {string.Join(", ", ValidTypes)}");

            ValidateValue(item);
        }

        public static void ValidateValue(ConfigurationItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            if (string.IsNullOrWhiteSpace(item.Value))
                throw new ArgumentException("Configuration value cannot be empty.", nameof(item.Value));

            var type = item.Type.ToLower();
            var value = item.Value;

            try
            {
                switch (type)
                {
                    case "string":
                        // String değer her zaman geçerli
                        break;
                    case "bool":
                        if (!bool.TryParse(value, out _))
                            throw new ArgumentException($"Invalid boolean value: {value}", nameof(item.Value));
                        break;
                    case "int":
                        if (!int.TryParse(value, out _))
                            throw new ArgumentException($"Invalid integer value: {value}", nameof(item.Value));
                        break;
                    case "double":
                        if (!double.TryParse(value, out _))
                            throw new ArgumentException($"Invalid double value: {value}", nameof(item.Value));
                        break;
                    case "decimal":
                        if (!decimal.TryParse(value, out _))
                            throw new ArgumentException($"Invalid decimal value: {value}", nameof(item.Value));
                        break;
                    case "datetime":
                        if (!DateTime.TryParse(value, out _))
                            throw new ArgumentException($"Invalid datetime value: {value}", nameof(item.Value));
                        break;
                    case "timespan":
                        if (!TimeSpan.TryParse(value, out _))
                            throw new ArgumentException($"Invalid timespan value: {value}", nameof(item.Value));
                        break;
                }
            }
            catch (FormatException ex)
            {
                throw new ArgumentException($"Invalid {type} value: {value}", nameof(item.Value), ex);
            }
        }
    }
}