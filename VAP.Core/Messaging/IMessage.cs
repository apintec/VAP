using System;

namespace VAP.Core.Messaging
{
    public interface IMessage
    {
        Guid MessageId { get; }
        DateTime Timestamp { get; }
    }

    public abstract class MessageBase : IMessage
    {
        public Guid MessageId { get; } = Guid.NewGuid();
        public DateTime Timestamp { get; } = DateTime.Now;
    }
}
