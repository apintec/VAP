namespace VAP.Core.Messaging.Messages;

/// <summary>任意模块需要写日志时发布（UI 订阅后追加到日志面板）</summary>
public sealed class LogMessage : MessageBase
{
    public LogLevel Level   { get; init; } = LogLevel.Info;
    public string   Source  { get; init; } = string.Empty;
    public string   Content { get; init; } = string.Empty;
}

public enum LogLevel { Debug, Info, Warning, Error }
