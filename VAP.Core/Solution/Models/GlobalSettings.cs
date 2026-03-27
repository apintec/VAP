namespace VAP.Core.Solution.Models;

/// <summary>全局设置</summary>
public sealed class GlobalSettings
{
    /// <summary>存图根目录（相对于 .vap 文件所在目录）</summary>
    public string SaveImagePath { get; set; } = "vgdata";

    /// <summary>是否存图</summary>
    public bool SaveImageEnabled { get; set; } = false;

    /// <summary>存图模式：All / NgOnly / OkOnly</summary>
    public string SaveImageMode { get; set; } = "NgOnly";

    /// <summary>界面语言</summary>
    public string Language { get; set; } = "zh-CN";

    /// <summary>数据保留天数（0=永久）</summary>
    public int DataRetentionDays { get; set; } = 30;

    /// <summary>自动运行时是否显示结果图</summary>
    public bool ShowResultImage { get; set; } = true;
}
