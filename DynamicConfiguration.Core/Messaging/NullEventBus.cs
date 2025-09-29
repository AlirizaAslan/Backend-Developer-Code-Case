using DynamicConfiguration.Core.Events;
using System;
using System.Threading.Tasks;

namespace DynamicConfiguration.Core.Messaging
{
    public class NullEventBus : IEventBus, IDisposable
    {
        public Task PublishAsync<TEvent>(TEvent @event) where TEvent : class
        {
            return Task.CompletedTask;
        }

        public Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class
        {
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            // Nothing to dispose
        }
    }
}