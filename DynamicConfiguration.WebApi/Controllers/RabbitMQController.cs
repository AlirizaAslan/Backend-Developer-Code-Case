using DynamicConfiguration.Core.Messaging;
using DynamicConfiguration.Core.Events;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace DynamicConfiguration.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RabbitMQController : ControllerBase
    {
        private readonly IEventBus _eventBus;
        private readonly ILogger<RabbitMQController> _logger;

        public RabbitMQController(IEventBus eventBus, ILogger<RabbitMQController> logger)
        {
            _eventBus = eventBus;
            _logger = logger;
        }

        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            try
            {
                var isRabbitMQConnected = _eventBus.GetType().Name != "NullEventBus";
                _logger.LogInformation("RabbitMQ status checked: {IsConnected}", isRabbitMQConnected);
                return Ok(new { IsConnected = isRabbitMQConnected });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking RabbitMQ status");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        [HttpPost("test")]
        public async Task<IActionResult> TestMessage()
        {
            try
            {
                await _eventBus.PublishAsync(new ConfigurationUpdatedEvent("TestApp", "TestKey", "TestValue"));
                _logger.LogInformation("Test message published successfully");
                return Ok(new { Message = "Test message published successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing test message");
                return StatusCode(500, new { Error = ex.Message });
            }
        }

        [HttpPost("test-rabbitmq")]
        public async Task<IActionResult> TestRabbitMQ()
        {
            try
            {
                var testEvent = new { Message = "Test message", Timestamp = DateTime.UtcNow };
                await _eventBus.PublishAsync(testEvent);

                _logger.LogInformation("Test message sent to RabbitMQ");
                return Ok(new { success = true, message = "Event published successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending test message to RabbitMQ");
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
        }


    }




}