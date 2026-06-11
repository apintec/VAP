namespace VAP.Core.Messaging.Messages
{
    public sealed class LogMessage : MessageBase
    {
        public LogLevel Level { get; set; } = LogLevel.Info;
        public string Source { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    public enum LogLevel { Debug, Info, Warning, Error }
}
