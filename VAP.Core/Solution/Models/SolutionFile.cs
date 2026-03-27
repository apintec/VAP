namespace VAP.Core.Solution.Models;

/// <summary>解决方案根文件（对应 .vap JSON）</summary>
public sealed class SolutionFile
{
    /// <summary>格式版本，用于兼容性判断</summary>
    public string Version { get; set; } = "1.0";

    /// <summary>项目名称</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>文件路径（运行时赋值，不序列化到文件）</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? FilePath { get; set; }

    /// <summary>最后修改时间</summary>
    public DateTime LastModified { get; set; } = DateTime.Now;

    /// <summary>视觉引擎列表</summary>
    public List<EngineConfig> Engines { get; set; } = new();

    /// <summary>相机配置列表</summary>
    public List<CameraConfig> Cameras { get; set; } = new();

    /// <summary>通讯配置列表</summary>
    public List<CommunicationConfig> Communications { get; set; } = new();

    /// <summary>全局设置</summary>
    public GlobalSettings GlobalSettings { get; set; } = new();
}
