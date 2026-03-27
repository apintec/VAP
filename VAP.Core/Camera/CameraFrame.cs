namespace VAP.Core.Camera;

/// <summary>单帧图像数据（不可变快照）</summary>
public sealed class CameraFrame
{
    public byte[]            Data        { get; init; } = Array.Empty<byte>();
    public int               Width       { get; init; }
    public int               Height      { get; init; }
    public CameraPixelFormat PixelFormat { get; init; } = CameraPixelFormat.Mono8;
    public long              FrameIndex  { get; init; }
    public DateTime          Timestamp   { get; init; } = DateTime.Now;

    /// <summary>行字节数</summary>
    public int Stride => PixelFormat switch
    {
        CameraPixelFormat.Rgb24 => Width * 3,
        _                       => Width
    };
}
