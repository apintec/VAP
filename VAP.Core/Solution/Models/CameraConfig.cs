namespace VAP.Core.Solution.Models;

/// <summary>相机配置</summary>
public sealed class CameraConfig
{
    public string Id   { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;

    /// <summary>相机类型（对应插件 IPlugin.Id 前缀），如 camera.simulated / camera.gige</summary>
    public string Type { get; set; } = "camera.simulated";

    /// <summary>连接字符串（IP、序列号等，格式由相机插件决定）</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>扩展参数</summary>
    public Dictionary<string, object?> Params { get; set; } = new();
}
