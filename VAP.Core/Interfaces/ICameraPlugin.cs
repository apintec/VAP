namespace VAP.Core.Interfaces;

/// <summary>相机插件接口</summary>
public interface ICameraPlugin : IPlugin
{
    bool IsConnected { get; }
    bool Connect();
    bool Disconnect();
    /// <summary>采集一帧图像，返回原始字节数据</summary>
    byte[]? GrabFrame();
}
