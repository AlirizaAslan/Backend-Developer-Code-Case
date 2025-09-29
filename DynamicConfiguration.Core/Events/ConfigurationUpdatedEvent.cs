namespace DynamicConfiguration.Core.Events
{
    public class ConfigurationUpdatedEvent
    {
        public string ApplicationName { get; }
        public string Key { get; }
        public string NewValue { get; }
        public DateTime UpdatedAt { get; }

        public ConfigurationUpdatedEvent(string applicationName, string key, string newValue)
        {
            ApplicationName = applicationName ?? throw new ArgumentNullException(nameof(applicationName));
            Key = key ?? throw new ArgumentNullException(nameof(key));
            NewValue = newValue ?? throw new ArgumentNullException(nameof(newValue));
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
