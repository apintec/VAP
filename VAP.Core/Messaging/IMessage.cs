namespace VAP.Core.Messaging;

/// <summary>消息基础接口</summary>
public interface IMessage
{
    /// <summary>消息唯一ID</summary>
    Guid MessageId { get; }
    /// <summary>消息产生时间</summary>
    DateTime Timestamp { get; }
}

/// <summary>消息基类，提供默认实现</summary>
public abstract class MessageBase : IMessage
{
    public Guid     MessageId { get; } = Guid.NewGuid();
    public DateTime Timestamp { get; } = DateTime.Now;
}
