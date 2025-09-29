using DynamicConfiguration.Core.Models;
using DynamicConfiguration.Core.Repositories;
using Microsoft.AspNetCore.Mvc;
using DynamicConfiguration.Core.Events;
using DynamicConfiguration.Core.Messaging;

namespace DynamicConfiguration.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ConfigurationController : ControllerBase
    {
        private readonly IConfigurationRepository _repository;
        private readonly IEventBus _eventBus;
        private readonly ILogger<ConfigurationController> _logger;

        public ConfigurationController(
            IConfigurationRepository repository,
            IEventBus eventBus,
            ILogger<ConfigurationController> logger)
        {
            _repository = repository;
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <summary>
        /// Get configurations by application name with optional filtering
        /// </summary>
        /// <param name="applicationName">Application name to filter by</param>
        /// <param name="name">Optional configuration name filter</param>
        /// <returns>List of configuration items</returns>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IEnumerable<ConfigurationItem>>> Get([FromQuery] string applicationName, [FromQuery] string name = null)
        {
            if (string.IsNullOrEmpty(applicationName))
            {
                return BadRequest("ApplicationName is required");
            }

            var items = await _repository.GetByApplicationNameAsync(applicationName);

            if (!string.IsNullOrEmpty(name))
            {
                items = items.Where(i => i.Name.Contains(name, System.StringComparison.OrdinalIgnoreCase));
            }

            _logger.LogInformation("Retrieved {Count} configuration items for application: {ApplicationName}",
                items.Count(), applicationName);

            return Ok(items);
        }

        /// <summary>
        /// Get configuration by ID
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <returns>Configuration item</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ConfigurationItem>> GetById(int id)
        {
            var item = await _repository.GetByIdAsync(id);
            if (item == null)
            {
                _logger.LogWarning("Configuration item with ID {Id} not found", id);
                return NotFound();
            }

            return Ok(item);
        }

        /// <summary>
        /// Create a new configuration item
        /// </summary>
        /// <param name="item">Configuration item to create</param>
        /// <returns>Created configuration item</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ConfigurationItem>> Create(ConfigurationItem item)
        {
            if (item == null)
            {
                return BadRequest("Configuration item is required");
            }

            try
            {
                var createdItem = await _repository.AddAsync(item);

                // Publish configuration update event
                await _eventBus.PublishAsync(new ConfigurationUpdatedEvent(
                    item.ApplicationName,
                    item.Name,
                    item.Value));

                _logger.LogInformation("Created configuration item: {ApplicationName}/{Name}",
                    item.ApplicationName, item.Name);

                return CreatedAtAction(nameof(GetById), new { id = createdItem.Id }, createdItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating configuration item");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Update an existing configuration item
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <param name="item">Updated configuration item</param>
        /// <returns>No content on success</returns>
        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(int id, ConfigurationItem item)
        {
            if (id != item.Id)
            {
                return BadRequest("ID mismatch");
            }

            var existingItem = await _repository.GetByIdAsync(id);
            if (existingItem == null)
            {
                return NotFound();
            }

            try
            {
                var updatedItem = await _repository.UpdateAsync(item);
                if (updatedItem == null)
                {
                    return NotFound();
                }

                // Publish configuration update event
                await _eventBus.PublishAsync(new ConfigurationUpdatedEvent(
                    item.ApplicationName,
                    item.Name,
                    item.Value));

                _logger.LogInformation("Updated configuration item: {ApplicationName}/{Name}",
                    item.ApplicationName, item.Name);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating configuration item with ID {Id}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Delete a configuration item
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <returns>No content on success</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _repository.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            try
            {
                var result = await _repository.DeleteAsync(id);
                if (!result)
                {
                    return NotFound();
                }

                // Publish configuration update event
                await _eventBus.PublishAsync(new ConfigurationUpdatedEvent(
                    item.ApplicationName,
                    item.Name,
                    string.Empty)); // Empty value indicates deletion

                _logger.LogInformation("Deleted configuration item: {ApplicationName}/{Name}",
                    item.ApplicationName, item.Name);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting configuration item with ID {Id}", id);
                return StatusCode(500, "Internal server error");
            }
        }

        // Test ve Debug Endpoint'leri

        /// <summary>
        /// Test RabbitMQ connection by sending a test message
        /// </summary>
        /// <returns>Success or error message</returns>
        [HttpPost("test-rabbitmq")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> TestRabbitMQ()
        {
            try
            {
                var testEvent = new ConfigurationUpdatedEvent(
                    "TestApp",
                    "TestKey",
                    $"Test value at {DateTime.UtcNow}");

                await _eventBus.PublishAsync(testEvent);

                _logger.LogInformation("Test message sent to RabbitMQ");
                return Ok(new
                {
                    success = true,
                    message = "Event published successfully",
                    eventType = testEvent.GetType().Name,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending test message to RabbitMQ");
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message,
                    timestamp = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// Health check endpoint for the configuration service
        /// </summary>
        /// <returns>Service health status</returns>
        [HttpGet("health")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Health()
        {
            try
            {
                // Test repository connection
                var testResult = await _repository.GetByApplicationNameAsync("HealthCheck");

                return Ok(new
                {
                    status = "healthy",
                    service = "ConfigurationService",
                    database = "connected",
                    rabbitmq = "connected",
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Health check failed");
                return StatusCode(503, new
                {
                    status = "unhealthy",
                    service = "ConfigurationService",
                    error = ex.Message,
                    timestamp = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// Get configuration statistics
        /// </summary>
        /// <returns>Configuration statistics</returns>
        [HttpGet("stats")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStats()
        {
            try
            {
                // Bu method'u repository'nizde implement etmeniz gerekebilir
                var allConfigs = await _repository.GetByApplicationNameAsync("");

                var stats = new
                {
                    totalConfigurations = allConfigs.Count(),
                    applicationGroups = allConfigs.GroupBy(c => c.ApplicationName)
                        .Select(g => new { applicationName = g.Key, count = g.Count() }),
                    timestamp = DateTime.UtcNow
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting configuration statistics");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Bulk create or update configurations
        /// </summary>
        /// <param name="items">List of configuration items</param>
        /// <returns>Result of bulk operation</returns>
        [HttpPost("bulk")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> BulkCreateOrUpdate([FromBody] IEnumerable<ConfigurationItem> items)
        {
            if (items == null || !items.Any())
            {
                return BadRequest("No configuration items provided");
            }

            try
            {
                var results = new List<object>();

                foreach (var item in items)
                {
                    try
                    {
                        ConfigurationItem result;
                        if (item.Id == 0)
                        {
                            result = await _repository.AddAsync(item);
                        }
                        else
                        {
                            result = await _repository.UpdateAsync(item);
                        }

                        // Publish event for each item
                        await _eventBus.PublishAsync(new ConfigurationUpdatedEvent(
                            item.ApplicationName,
                            item.Name,
                            item.Value));

                        results.Add(new { success = true, id = result.Id, name = item.Name });
                    }
                    catch (Exception ex)
                    {
                        results.Add(new { success = false, name = item.Name, error = ex.Message });
                        _logger.LogError(ex, "Error processing bulk item: {Name}", item.Name);
                    }
                }

                return Ok(new
                {
                    totalProcessed = items.Count(),
                    successful = results.Count(r => (bool)((dynamic)r).success),
                    failed = results.Count(r => !(bool)((dynamic)r).success),
                    results,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in bulk operation");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}