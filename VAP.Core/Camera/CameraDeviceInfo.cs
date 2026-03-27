namespace VAP.Core.Camera;

/// <summary>枚举到的相机设备描述（轻量，不含连接资源）</summary>
public sealed class CameraDeviceInfo
{
    public string Id               { get; init; } = string.Empty;
    public string Name             { get; init; } = string.Empty;
    /// <summary>设备类型：Simulated / GigE / USB3 / CameraLink …</summary>
    public string DeviceClass      { get; init; } = string.Empty;
    public string ConnectionString { get; init; } = string.Empty;

    public override string ToString() => $"{Name}  [{DeviceClass}]";
}
