using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace VAP.Core.Messaging
{
    public sealed class MessageBus : IMessageBus
    {
        public static readonly MessageBus Default = new MessageBus();

        private readonly ConcurrentDictionary<Type, List<Delegate>> _syncHandlers = new ConcurrentDictionary<Type, List<Delegate>>();
        private readonly ConcurrentDictionary<Type, List<Delegate>> _asyncHandlers = new ConcurrentDictionary<Type, List<Delegate>>();
        private readonly ReaderWriterLockSlim _lock = new ReaderWriterLockSlim(LockRecursionPolicy.SupportsRecursion);

        public void Subscribe<T>(Action<T> handler) where T : IMessage
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            AddHandler(_syncHandlers, typeof(T), handler);
        }

        public void Subscribe<T>(Func<T, Task> handler) where T : IMessage
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            AddHandler(_asyncHandlers, typeof(T), handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : IMessage
        {
            RemoveHandler(_syncHandlers, typeof(T), handler);
        }

        public void Unsubscribe<T>(Func<T, Task> handler) where T : IMessage
        {
            RemoveHandler(_asyncHandlers, typeof(T), handler);
        }

        public void Publish<T>(T message) where T : IMessage
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            foreach (var handler in GetHandlers<T>(_syncHandlers))
            {
                try { ((Action<T>)handler)(message); }
                catch (Exception ex) { OnHandlerException(handler, ex); }
            }

            var asyncHandlers = GetHandlers<T>(_asyncHandlers);
            if (asyncHandlers.Count > 0)
                _ = Task.Run(() => InvokeAsyncHandlers(asyncHandlers, message, CancellationToken.None));
        }

        public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : IMessage
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            foreach (var handler in GetHandlers<T>(_syncHandlers))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try { ((Action<T>)handler)(message); }
                catch (Exception ex) { OnHandlerException(handler, ex); }
            }

            var asyncHandlers = GetHandlers<T>(_asyncHandlers);
            if (asyncHandlers.Count > 0)
                await InvokeAsyncHandlers(asyncHandlers, message, cancellationToken);
        }

        private void AddHandler(ConcurrentDictionary<Type, List<Delegate>> dict, Type type, Delegate handler)
        {
            _lock.EnterWriteLock();
            try
            {
                var list = dict.GetOrAdd(type, _ => new List<Delegate>());
                list.Add(handler);
            }
            finally { _lock.ExitWriteLock(); }
        }

        private void RemoveHandler(ConcurrentDictionary<Type, List<Delegate>> dict, Type type, Delegate handler)
        {
            _lock.EnterWriteLock();
            try
            {
                List<Delegate> list;
                if (dict.TryGetValue(type, out list))
                    list.Remove(handler);
            }
            finally { _lock.ExitWriteLock(); }
        }

        private List<Delegate> GetHandlers<T>(ConcurrentDictionary<Type, List<Delegate>> dict)
        {
            _lock.EnterReadLock();
            try
            {
                List<Delegate> list;
                if (dict.TryGetValue(typeof(T), out list))
                    return new List<Delegate>(list);
                return new List<Delegate>();
            }
            finally { _lock.ExitReadLock(); }
        }

        private static async Task InvokeAsyncHandlers<T>(List<Delegate> handlers, T message, CancellationToken cancellationToken) where T : IMessage
        {
            var tasks = handlers.Select(async h =>
            {
                try { await ((Func<T, Task>)h)(message); }
                catch (Exception ex) { OnHandlerException(h, ex); }
            });
            await Task.WhenAll(tasks);
        }

        private static void OnHandlerException(Delegate handler, Exception ex)
        {
            Console.WriteLine($"[MessageBus] Handler exception {handler.Method.Name}: {ex.Message}");
        }
    }
}
