using DynamicConfiguration.Core;
using DynamicConfiguration.Core.Cache;
using DynamicConfiguration.Core.Events;
using DynamicConfiguration.Core.Listeners;
using DynamicConfiguration.Core.Messaging;
using DynamicConfiguration.Core.Repositories;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Add health checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Dynamic Configuration API", Version = "v1" });
});

// Add logging
builder.Services.AddLogging();

// Add Razor Pages for web UI
builder.Services.AddRazorPages();

// Register the configuration repository
builder.Services.AddSingleton<IConfigurationRepository>(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "InMemory";
    var storageType = Enum.Parse<StorageType>(builder.Configuration["StorageType"] ?? "InMemory");

    return ConfigurationReaderFactory.CreateRepository(storageType, connectionString);
});

// Register cache
builder.Services.AddSingleton<IConfigurationCache, ConfigurationMemoryCache>();


// Program.cs veya Startup.cs
builder.Services.AddSingleton<IEventBus>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<RabbitMQEventBus>>();
    var connectionString = builder.Configuration.GetConnectionString("RabbitMQ") ?? "amqp://admin:password@rabbitmq:5672/";
    return new RabbitMQEventBus(logger, connectionString);
});
// Register configuration update listener
builder.Services.AddSingleton<ConfigurationUpdateListener>();

// Register the configuration reader
builder.Services.AddSingleton<IConfigurationReader>(provider =>
{
    var applicationName = "DynamicConfiguration.WebApi";
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "InMemory";
    var storageType = Enum.Parse<StorageType>(builder.Configuration["StorageType"] ?? "InMemory");
    var refreshTimerIntervalInMs = int.Parse(builder.Configuration["RefreshTimerIntervalInMs"] ?? "30000");

    var repository = ConfigurationReaderFactory.CreateRepository(storageType, connectionString);
    var cache = provider.GetRequiredService<IConfigurationCache>();
    var eventBus = provider.GetRequiredService<IEventBus>();
    var logger = provider.GetRequiredService<ILogger<ConfigurationReader>>();

    var reader = new ConfigurationReader(
        applicationName,
        repository,
        cache,
        eventBus,
        refreshTimerIntervalInMs,
        logger);

    reader.Start();
    return reader;
});

// Register hosted service for event subscription
builder.Services.AddHostedService<ConfigurationUpdateBackgroundService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Dynamic Configuration API v1"));
}

// Add health check endpoint
app.MapHealthChecks("/health");

// Add a simple test endpoint
app.MapGet("/test", () => "API is working!");

// Add RabbitMQ test endpoint
app.MapGet("/api/rabbitmq/test", async (IEventBus eventBus, ILogger<Program> logger) =>
{
    try
    {
        var isRabbitMQConnected = eventBus.GetType().Name != "NullEventBus";
        logger.LogInformation("RabbitMQ test endpoint called. IsConnected: {IsConnected}", isRabbitMQConnected);

        if (isRabbitMQConnected)
        {
            await eventBus.PublishAsync(new ConfigurationUpdatedEvent("TestApp", "TestKey", "TestValue"));
            logger.LogInformation("Test message published successfully");
        }

        return Results.Ok(new
        {
            IsConnected = isRabbitMQConnected,
            Message = isRabbitMQConnected ? "Test message published" : "Using null event bus"
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error in RabbitMQ test endpoint");
        return Results.Problem(ex.Message);
    }
});

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

// Add fallback to index page
app.MapFallbackToPage("/Index");

app.Run();

// Background service for event subscription
public class ConfigurationUpdateBackgroundService : BackgroundService
{
    private readonly ConfigurationUpdateListener _listener;
    private readonly IEventBus _eventBus;
    private readonly ILogger<ConfigurationUpdateBackgroundService> _logger;

    public ConfigurationUpdateBackgroundService(
        ConfigurationUpdateListener listener,
        IEventBus eventBus,
        ILogger<ConfigurationUpdateBackgroundService> logger)
    {
        _listener = listener;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("Subscribing to configuration update events");
            await _eventBus.SubscribeAsync<ConfigurationUpdatedEvent>(@event =>
            {
                _logger.LogInformation("Received configuration update event for {ApplicationName}/{Key}",
                    @event.ApplicationName, @event.Key);
                return _listener.HandleConfigurationUpdate(@event);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing to configuration update events");
        }
    }
}