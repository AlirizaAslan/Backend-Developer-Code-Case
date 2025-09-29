using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace DynamicConfiguration.Core.Messaging
{
    public class RabbitMQEventBus : IEventBus, IDisposable
    {
        private readonly ILogger<RabbitMQEventBus> _logger;
        private IConnection _connection;
        private IModel _channel;
        private readonly string _exchangeName = "dynamic_config_events";
        private readonly Dictionary<string, Type> _handlers = new Dictionary<string, Type>();
        private readonly Dictionary<string, List<Func<object, Task>>> _handlersList = new Dictionary<string, List<Func<object, Task>>>();
        private readonly string _connectionString;
        private bool _disposed = false;
        private bool _isConnected = false;

        public RabbitMQEventBus(ILogger<RabbitMQEventBus> logger, string connectionString)
        {
            _logger = logger;
            _connectionString = connectionString;

            InitializeConnection();
        }

        private void InitializeConnection()
        {
            try
            {
                _logger.LogInformation("Attempting to connect to RabbitMQ with connection string: {ConnectionString}", _connectionString);

                var factory = new ConnectionFactory();

                // Connection string'i parse et
                if (_connectionString.StartsWith("amqp://"))
                {
                    factory.Uri = new Uri(_connectionString);
                }
                else
                {
                    // Manuel olarak ayarla
                    factory.HostName = "rabbitmq"; // Docker service name
                    factory.Port = 5672;
                    factory.UserName = "admin";
                    factory.Password = "password";
                    factory.VirtualHost = "/";
                }

                factory.DispatchConsumersAsync = true;
                factory.AutomaticRecoveryEnabled = true;
                factory.NetworkRecoveryInterval = TimeSpan.FromSeconds(10);
                factory.RequestedHeartbeat = TimeSpan.FromSeconds(60);
                factory.RequestedConnectionTimeout = TimeSpan.FromSeconds(30);

                // Connection oluştur
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _isConnected = true;

                // Exchange'i declare et
                _channel.ExchangeDeclare(_exchangeName, ExchangeType.Fanout, durable: true);

                // Connection event'lerini dinle
                _connection.ConnectionShutdown += OnConnectionShutdown;
                _connection.CallbackException += OnCallbackException;

                _logger.LogInformation("Successfully connected to RabbitMQ. Connection state: Open");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to RabbitMQ. Connection string: {ConnectionString}", _connectionString);
                _connection = null;
                _channel = null;
                _isConnected = false;

                // Yeniden bağlanmayı dene (opsiyonel)
                Task.Run(async () =>
                {
                    await Task.Delay(5000); // 5 saniye bekle
                    if (!_disposed)
                    {
                        _logger.LogInformation("Attempting to reconnect to RabbitMQ...");
                        InitializeConnection();
                    }
                });
            }
        }

        private void OnCallbackException(object sender, CallbackExceptionEventArgs e)
        {
            _logger.LogError(e.Exception, "RabbitMQ callback exception occurred");
            _isConnected = false;
        }

        private void OnConnectionShutdown(object sender, ShutdownEventArgs e)
        {
            _logger.LogWarning("RabbitMQ connection shutdown. ReplyCode: {ReplyCode}, ReplyText: {ReplyText}",
                e.ReplyCode, e.ReplyText);
            _isConnected = false;
        }

        private bool IsConnectionHealthy()
        {
            try
            {
                return _connection != null && _connection.IsOpen && _channel != null && !_channel.IsClosed && _isConnected;
            }
            catch
            {
                return false;
            }
        }

        public async Task PublishAsync<TEvent>(TEvent @event) where TEvent : class
        {
            if (!IsConnectionHealthy())
            {
                _logger.LogWarning("RabbitMQ connection not healthy. Event not published.");

                // Yeniden bağlanmayı dene
                InitializeConnection();

                if (!IsConnectionHealthy())
                {
                    _logger.LogError("Failed to reconnect to RabbitMQ. Event not published.");
                    return;
                }
            }

            try
            {
                var eventName = @event.GetType().Name;
                var message = JsonConvert.SerializeObject(@event);
                var body = Encoding.UTF8.GetBytes(message);

                var properties = _channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.DeliveryMode = 2; // Persistent message

                _channel.BasicPublish(
                    exchange: _exchangeName,
                    routingKey: "",
                    basicProperties: properties,
                    body: body);

                _logger.LogInformation("Event published successfully: {EventName}", eventName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing event: {EventName}", @event.GetType().Name);
                _isConnected = false;

                // Channel kapatılmışsa yeniden oluştur
                try
                {
                    if (_channel != null && _channel.IsClosed)
                    {
                        _logger.LogInformation("Channel is closed, attempting to recreate...");
                        InitializeConnection();
                    }
                }
                catch (Exception reconnectEx)
                {
                    _logger.LogError(reconnectEx, "Error during reconnection attempt");
                }
            }
        }

        public Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class
        {
            if (!IsConnectionHealthy())
            {
                _logger.LogWarning("RabbitMQ connection not healthy. Event subscription failed.");

                // Yeniden bağlanmayı dene
                InitializeConnection();

                if (!IsConnectionHealthy())
                {
                    _logger.LogError("Failed to reconnect to RabbitMQ. Event subscription failed.");
                    return Task.CompletedTask;
                }
            }

            var eventName = typeof(TEvent).Name;

            try
            {
                if (!_handlers.ContainsKey(eventName))
                {
                    _handlers.Add(eventName, typeof(TEvent));

                    var queueName = $"dynamic_config_{eventName}_{Environment.MachineName}_{Guid.NewGuid():N}";

                    var queueDeclareResult = _channel.QueueDeclare(
                        queue: queueName,
                        durable: true,
                        exclusive: false,
                        autoDelete: true); // Auto-delete when no consumers

                    _channel.QueueBind(queueDeclareResult.QueueName, _exchangeName, "");

                    var consumer = new AsyncEventingBasicConsumer(_channel);

                    consumer.Received += async (sender, ea) =>
                    {
                        try
                        {
                            var body = ea.Body.ToArray();
                            var message = Encoding.UTF8.GetString(body);
                            var eventType = _handlers[eventName];
                            var @event = JsonConvert.DeserializeObject(message, eventType);

                            if (@event != null)
                            {
                                await handler((TEvent)@event);
                                _logger.LogDebug("Successfully processed event: {EventName}", eventName);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error processing event: {EventName}", eventName);
                        }
                    };

                    _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
                    _channel.BasicConsume(queueDeclareResult.QueueName, autoAck: true, consumer);

                    _logger.LogInformation("Successfully subscribed to event: {EventName}, Queue: {QueueName}",
                        eventName, queueDeclareResult.QueueName);
                }

                if (!_handlersList.ContainsKey(eventName))
                {
                    _handlersList.Add(eventName, new List<Func<object, Task>>());
                }

                _handlersList[eventName].Add(@event => handler((TEvent)@event));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error subscribing to event: {EventName}", eventName);
            }

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _isConnected = false;

            try
            {
                _logger.LogInformation("Disposing RabbitMQ EventBus...");

                // Channel'ı güvenli bir şekilde kapat
                if (_channel != null)
                {
                    try
                    {
                        if (!_channel.IsClosed)
                        {
                            _channel.Close();
                        }
                        _channel.Dispose();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error closing channel during dispose");
                    }
                }

                // Connection'ı güvenli bir şekilde kapat
                if (_connection != null)
                {
                    try
                    {
                        if (_connection.IsOpen)
                        {
                            _connection.Close();
                        }
                        _connection.Dispose();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error closing connection during dispose");
                    }
                }

                _logger.LogInformation("RabbitMQ EventBus disposed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing RabbitMQ EventBus");
            }
        }
    }
}