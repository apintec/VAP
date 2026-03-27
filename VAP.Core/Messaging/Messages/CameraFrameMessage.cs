namespace VAP.Core.Messaging.Messages;

/// <summary>相机采集到新帧时发布</summary>
public sealed class CameraFrameMessage : MessageBase
{
    public string CameraId    { get; init; } = string.Empty;
    public byte[] FrameData   { get; init; } = Array.Empty<byte>();
    public int    Width       { get; init; }
    public int    Height      { get; init; }
    public long   FrameIndex  { get; init; }
    /// <summary>"Mono8" | "BayerRG8" | "Rgb24"</summary>
    public string PixelFormat { get; init; } = "Mono8";
}
