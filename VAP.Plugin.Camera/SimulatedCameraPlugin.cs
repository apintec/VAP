using VAP.Core.Interfaces;

namespace VAP.Plugin.Camera;

/// <summary>模拟相机插件（开发/测试用）</summary>
public class SimulatedCameraPlugin : ICameraPlugin
{
    public string Id => "camera.simulated";
    public string Name => "模拟相机";
    public string Version => "1.0.0";
    public bool IsConnected { get; private set; }

    public void Initialize() { }
    public void Shutdown() => Disconnect();

    public bool Connect() { IsConnected = true; return true; }
    public bool Disconnect() { IsConnected = false; return true; }

    /// <summary>返回空白测试帧 640×480 灰度</summary>
    public byte[]? GrabFrame()
    {
        if (!IsConnected) return null;
        return new byte[640 * 480];
    }
}
