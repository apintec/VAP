namespace VAP.Core.Solution.Models;

/// <summary>画面（采集帧）配置</summary>
public sealed class ViewConfig
{
    public string Id   { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;

    /// <summary>覆盖引擎级别的相机绑定（null 则继承引擎设置）</summary>
    public string? CameraId { get; set; }

    /// <summary>条码产生条件：External / Timestamp / Algorithm</summary>
    public string BarcodeCondition { get; set; } = "Timestamp";

    /// <summary>采集与检测参数</summary>
    public InspectionParams InspectionParams { get; set; } = new();

    /// <summary>算法链（按顺序执行）</summary>
    public List<AlgorithmEntry> AlgorithmChain { get; set; } = new();
}
