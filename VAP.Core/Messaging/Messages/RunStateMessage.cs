namespace VAP.Core.Messaging.Messages;

/// <summary>运行状态变更时发布</summary>
public sealed class RunStateMessage : MessageBase
{
    public RunStateKind State  { get; init; }
    public string?      Reason { get; init; }
}

public enum RunStateKind { Started, SingleRun, Paused, Stopped, DebugMode }
