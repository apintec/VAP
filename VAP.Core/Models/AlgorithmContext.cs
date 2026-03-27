using VAP.Core.Imaging;

namespace VAP.Core.Models;

/// <summary>
/// 算法执行上下文 — 携带待处理图像及运行参数。
/// <see cref="Image"/> 是主要输入；<see cref="Parameters"/> 可传入阈值、ROI、模式等配置。
/// </summary>
public class AlgorithmContext
{
    /// <summary>待处理图像（核心输入）</summary>
    public ImageData? Image { get; set; }

    /// <summary>算法运行参数（阈值、ROI、模式等）</summary>
    public Dictionary<string, object> Parameters { get; set; } = new();

    // ── 便捷访问器（保持与旧代码的兼容性）─────────────────────────

    /// <summary>像素数据（= Image?.PixelData）</summary>
    public byte[]? PixelData => Image?.PixelData;

    /// <summary>图像宽度（= Image?.Width ?? 0）</summary>
    public int Width => Image?.Width ?? 0;

    /// <summary>图像高度（= Image?.Height ?? 0）</summary>
    public int Height => Image?.Height ?? 0;
}
