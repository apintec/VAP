namespace VAP.Core.Imaging;

/// <summary>
/// 视觉平台通用图像数据模型。
/// 贯穿整个处理管道：相机采集 → 预处理 → 算法执行 → 结果输出。
/// </summary>
public class ImageData
{
    // ── 基础属性（用户指定） ─────────────────────────────────────

    public int    Width          { get; set; }
    public int    Height         { get; set; }
    /// <summary>通道数：1 = 灰度 (Mono8)，3 = 彩色 (RGB24)</summary>
    public int    Channels       { get; set; } = 1;
    /// <summary>位深：8 = Mono8/RGB24，16 = Mono16</summary>
    public int    BitDepth       { get; set; } = 8;
    /// <summary>像素原始字节：行主序，stride = Width × Channels × BytesPerPixel</summary>
    public byte[] PixelData      { get; set; } = Array.Empty<byte>();
    public DateTime Timestamp    { get; set; } = DateTime.Now;
    public string SourceCameraId { get; set; } = string.Empty;
    /// <summary>扩展字段：帧号、像素格式、ROI、标定信息等</summary>
    public Dictionary<string, object> Metadata { get; set; } = new();

    // ── 计算属性 ─────────────────────────────────────────────────

    /// <summary>每像素字节数（BitDepth &gt; 8 时为 2，否则为 1）</summary>
    public int BytesPerSample => BitDepth > 8 ? 2 : 1;

    /// <summary>单行字节数（= Width × Channels × BytesPerSample）</summary>
    public int Stride => Width * Channels * BytesPerSample;

    /// <summary>总字节数（= Stride × Height）</summary>
    public int DataSize => Stride * Height;

    /// <summary>是否为空图像</summary>
    public bool IsEmpty => PixelData.Length == 0 || Width == 0 || Height == 0;

    // ── 工厂方法 ─────────────────────────────────────────────────

    /// <summary>从原始字节数组创建图像</summary>
    public static ImageData FromBytes(
        byte[] data, int width, int height,
        int channels = 1, string cameraId = "")
        => new()
        {
            PixelData      = data,
            Width          = width,
            Height         = height,
            Channels       = channels,
            SourceCameraId = cameraId,
            Timestamp      = DateTime.Now
        };

    /// <summary>创建同尺寸的空白图像（全零像素）</summary>
    public ImageData CreateSameSize()
        => new()
        {
            Width     = Width,
            Height    = Height,
            Channels  = Channels,
            BitDepth  = BitDepth,
            PixelData = new byte[DataSize],
            Timestamp = DateTime.Now
        };

    /// <summary>获取指定像素的所有通道值（Span，无额外分配）</summary>
    public ReadOnlySpan<byte> GetPixel(int x, int y)
        => PixelData.AsSpan(y * Stride + x * Channels * BytesPerSample, Channels * BytesPerSample);

    /// <summary>安全克隆（深拷贝 PixelData 和 Metadata）</summary>
    public ImageData Clone()
    {
        var copy = (ImageData)MemberwiseClone();
        copy.PixelData = (byte[])PixelData.Clone();
        copy.Metadata  = new Dictionary<string, object>(Metadata);
        return copy;
    }

    public override string ToString()
        => $"ImageData [{Width}×{Height}×{Channels}ch {BitDepth}bit  cam={SourceCameraId}  {Timestamp:HH:mm:ss.fff}]";
}
