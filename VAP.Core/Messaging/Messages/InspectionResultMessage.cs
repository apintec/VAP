using VAP.Core.Models;

namespace VAP.Core.Messaging.Messages;

/// <summary>视觉引擎完成一次检测时发布</summary>
public sealed class InspectionResultMessage : MessageBase
{
    public string           EngineId { get; init; } = string.Empty;
    public InspectionResult Result   { get; init; } = new();
}
