using DynamicConfiguration.Core;
using System;
using System.Threading;

namespace DynamicConfiguration.Example
{
    class Program
    {
        static void Main(string[] args)
        {
            // Create configuration reader
            var configurationReader = ConfigurationReaderFactory.Create(
                "SERVICE-A",
                "mongodb://localhost:27017/DynamicConfiguration",
                5000  // Refresh every 5 seconds
            );

            // Start the configuration reader
            configurationReader.Start();

            // Get and display configuration values
            try
            {
                var siteName = configurationReader.GetValue<string>("SiteName");
                Console.WriteLine($"SiteName: {siteName}");

                // Try to get a configuration that doesn't exist
                try
                {
                    var nonExistentValue = configurationReader.GetValue<string>("NonExistentKey");
                }
                catch (KeyNotFoundException ex)
                {
                    Console.WriteLine($"Expected error: {ex.Message}");
                }

                // Try to get a configuration with wrong type
                try
                {
                    var wrongTypeValue = configurationReader.GetValue<int>("SiteName");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Expected error: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            // Keep the application running
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();

            // Stop the configuration reader
            configurationReader.Stop();
        }
    }
}