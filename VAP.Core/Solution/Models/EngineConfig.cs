namespace VAP.Core.Solution.Models;

/// <summary>视觉引擎配置</summary>
public sealed class EngineConfig
{
    public string Id   { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;

    /// <summary>绑定的相机 ID</summary>
    public string? CameraId { get; set; }

    /// <summary>是否启用</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>该引擎下的画面列表</summary>
    public List<ViewConfig> Views { get; set; } = new();
}
