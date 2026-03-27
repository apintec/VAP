using VAP.Core.Camera;
using VAP.Core.Models;

namespace VAP.Core.Imaging;

/// <summary>
/// <see cref="ImageData"/> 与其他类型之间的转换扩展。
/// </summary>
public static class ImageDataExtensions
{
    // ── CameraFrame → ImageData ──────────────────────────────────

    /// <summary>将相机帧转换为平台通用图像数据</summary>
    public static ImageData ToImageData(this CameraFrame frame, string cameraId = "")
    {
        int channels = frame.PixelFormat == CameraPixelFormat.Rgb24 ? 3 : 1;
        return new ImageData
        {
            Width          = frame.Width,
            Height         = frame.Height,
            Channels       = channels,
            PixelData      = frame.Data,
            Timestamp      = frame.Timestamp,
            SourceCameraId = cameraId,
            Metadata =
            {
                ["frameIndex"]  = frame.FrameIndex,
                ["pixelFormat"] = frame.PixelFormat.ToString()
            }
        };
    }

    // ── ImageData → AlgorithmContext ─────────────────────────────

    /// <summary>
    /// 将 <see cref="ImageData"/> 包装成算法执行上下文。
    /// 算法参数可通过 <paramref name="parameters"/> 传入。
    /// </summary>
    public static AlgorithmContext ToAlgorithmContext(
        this ImageData image,
        Dictionary<string, object>? parameters = null)
        => new()
        {
            Image      = image,
            Parameters = parameters ?? new Dictionary<string, object>()
        };
}
