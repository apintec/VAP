using System;
using System.Threading;
using System.Threading.Tasks;

namespace VAP.Core.Messaging
{
    public interface IMessageBus
    {
        void Subscribe<T>(Action<T> handler) where T : IMessage;
        void Subscribe<T>(Func<T, Task> handler) where T : IMessage;
        void Unsubscribe<T>(Action<T> handler) where T : IMessage;
        void Unsubscribe<T>(Func<T, Task> handler) where T : IMessage;
        void Publish<T>(T message) where T : IMessage;
        Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : IMessage;
    }
}
