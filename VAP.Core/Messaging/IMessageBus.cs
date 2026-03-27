namespace VAP.Core.Messaging;

/// <summary>
/// 消息总线接口 — 发布/订阅模式，用于模块间解耦通信
/// </summary>
public interface IMessageBus
{
    /// <summary>订阅同步消息处理器</summary>
    void Subscribe<T>(Action<T> handler) where T : IMessage;

    /// <summary>订阅异步消息处理器</summary>
    void Subscribe<T>(Func<T, Task> handler) where T : IMessage;

    /// <summary>取消订阅同步处理器</summary>
    void Unsubscribe<T>(Action<T> handler) where T : IMessage;

    /// <summary>取消订阅异步处理器</summary>
    void Unsubscribe<T>(Func<T, Task> handler) where T : IMessage;

    /// <summary>同步发布消息（依次调用所有同步订阅者，异步订阅者以 fire-and-forget 方式触发）</summary>
    void Publish<T>(T message) where T : IMessage;

    /// <summary>异步发布消息（等待所有异步订阅者完成）</summary>
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default) where T : IMessage;
}
