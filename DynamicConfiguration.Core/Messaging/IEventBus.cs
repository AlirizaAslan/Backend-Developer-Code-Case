using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DynamicConfiguration.Core.Messaging
{
    public interface IEventBus
    {
        Task PublishAsync<TEvent>(TEvent @event) where TEvent : class;
        Task SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class;
    }
}