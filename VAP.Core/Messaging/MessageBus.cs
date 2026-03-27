using System.Collections.Concurrent;

namespace VAP.Core.Messaging;

/// <summary>
/// 消息总线实现。
/// 线程安全，支持同步/异步双通道，订阅者引发的异常不会影响其他订阅者。
/// </summary>
public sealed class MessageBus : IMessageBus
{
    /// <summary>全局单例（也可通过 DI 注入）</summary>
    public static readonly MessageBus Default = new();

    // Type → 同步处理器列表
    private readonly ConcurrentDictionary<Type, List<Delegate>> _syncHandlers  = new();
    // Type → 异步处理器列表
    private readonly ConcurrentDictionary<Type, List<Delegate>> _asyncHandlers = new();
    private readonly ReaderWriterLockSlim _lock = new(LockRecursionPolicy.SupportsRecursion);

    // ─────────────────────── Subscribe ───────────────────────

    public void Subscribe<T>(Action<T> handler) where T : IMessage
    {
        ArgumentNullException.ThrowIfNull(handler);
        AddHandler(_syncHandlers, typeof(T), handler);
    }

    public void Subscribe<T>(Func<T, Task> handler) where T : IMessage
    {
        ArgumentNullException.ThrowIfNull(handler);
        AddHandler(_asyncHandlers, typeof(T), handler);
    }

    // ─────────────────────── Unsubscribe ─────────────────────

    public void Unsubscribe<T>(Action<T> handler) where T : IMessage
        => RemoveHandler(_syncHandlers, typeof(T), handler);

    public void Unsubscribe<T>(Func<T, Task> handler) where T : IMessage
        => RemoveHandler(_asyncHandlers, typeof(T), handler);

    // ─────────────────────── Publish (同步) ──────────────────

    public void Publish<T>(T message) where T : IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        // 调用所有同步处理器
        foreach (var handler in GetHandlers<T>(_syncHandlers))
        {
            try { ((Action<T>)handler)(message); }
            catch (Exception ex) { OnHandlerException(handler, ex); }
        }

        // 异步处理器以 fire-and-forget 方式触发（不等待）
        var asyncHandlers = GetHandlers<T>(_asyncHandlers);
        if (asyncHandlers.Count > 0)
            _ = Task.Run(() => InvokeAsyncHandlers(asyncHandlers, message, CancellationToken.None));
    }

    // ─────────────────────── PublishAsync (异步) ─────────────

    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
        where T : IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        // 同步处理器在当前线程执行
        foreach (var handler in GetHandlers<T>(_syncHandlers))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { ((Action<T>)handler)(message); }
            catch (Exception ex) { OnHandlerException(handler, ex); }
        }

        // 异步处理器并发执行，等待全部完成
        var asyncHandlers = GetHandlers<T>(_asyncHandlers);
        if (asyncHandlers.Count > 0)
            await InvokeAsyncHandlers(asyncHandlers, message, cancellationToken);
    }

    // ─────────────────────── 内部辅助 ────────────────────────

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
            if (dict.TryGetValue(type, out var list))
                list.Remove(handler);
        }
        finally { _lock.ExitWriteLock(); }
    }

    private List<Delegate> GetHandlers<T>(ConcurrentDictionary<Type, List<Delegate>> dict)
    {
        _lock.EnterReadLock();
        try
        {
            return dict.TryGetValue(typeof(T), out var list)
                ? new List<Delegate>(list)   // 快照，避免迭代时被修改
                : new List<Delegate>();
        }
        finally { _lock.ExitReadLock(); }
    }

    private static async Task InvokeAsyncHandlers<T>(
        List<Delegate> handlers, T message, CancellationToken cancellationToken)
        where T : IMessage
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
        // 默认输出到控制台，宿主可替换为日志系统
        Console.WriteLine($"[MessageBus] 处理器异常 {handler.Method.Name}: {ex.Message}");
    }
}
