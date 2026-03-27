using VAP.Core.Imaging;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

/// <summary>
/// 图像预处理器 — 在算法链执行前对图像进行标准化处理。
/// <list type="bullet">
///   <item>RGB24 → Mono8 灰度转换（当 InspectionParams.PixelFormat == "Mono8" 时）</item>
///   <item>后续可扩展：高斯模糊、直方图均衡、ROI 裁剪等</item>
/// </list>
/// </summary>
public static class ImagePreprocessor
{
    /// <summary>
    /// 根据 <paramref name="p"/> 中的格式要求对图像进行预处理，返回处理后的副本或原图。
    /// </summary>
    public static ImageData Apply(ImageData image, InspectionParams p)
    {
        // RGB24 → Mono8 灰度转换
        if (image.Channels == 3 && p.PixelFormat == "Mono8")
            return ConvertRgbToMono(image);

        return image;   // 其他情况直接透传
    }

    // ── 私有转换方法 ──────────────────────────────────────────────

    private static ImageData ConvertRgbToMono(ImageData src)
    {
        var mono = new byte[src.Width * src.Height];
        var rgb  = src.PixelData;

        // BT.601 亮度权重
        for (int i = 0, j = 0; j < rgb.Length - 2 && i < mono.Length; i++, j += 3)
            mono[i] = (byte)(0.299 * rgb[j] + 0.587 * rgb[j + 1] + 0.114 * rgb[j + 2]);

        return new ImageData
        {
            Width          = src.Width,
            Height         = src.Height,
            Channels       = 1,
            BitDepth       = 8,
            PixelData      = mono,
            Timestamp      = src.Timestamp,
            SourceCameraId = src.SourceCameraId,
            Metadata       = src.Metadata
        };
    }
}
