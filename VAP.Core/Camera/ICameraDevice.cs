namespace VAP.Core.Camera;

/// <summary>
/// 相机设备运行时接口。
/// 实现类可以是模拟相机、GigE 相机、USB 相机等。
/// 区别于 <c>ICameraPlugin</c>（插件 DLL 加载接口）。
/// </summary>
public interface ICameraDevice
{
    string            Id          { get; }
    string            Name        { get; }
    bool              IsConnected { get; }
    bool              IsGrabbing  { get; }

    // ── 采集参数 ──────────────────────────────────────────────────
    double ExposureUs { get; set; }
    double GainDb     { get; set; }
    int    Width      { get; }
    int    Height     { get; }

    /// <summary>连接/断开或采集状态变化时触发（可在任意线程）</summary>
    event EventHandler? StateChanged;

    // ── 生命周期 ──────────────────────────────────────────────────
    Task<bool>         ConnectAsync();
    Task               DisconnectAsync();

    // ── 采集 ──────────────────────────────────────────────────────
    /// <summary>单拍一帧</summary>
    Task<CameraFrame?> GrabFrameAsync();

    /// <summary>
    /// 连续采集：在后台循环调用 <paramref name="onFrame"/>，
    /// 直到 <paramref name="ct"/> 被取消。
    /// </summary>
    Task StartContinuousAsync(Action<CameraFrame> onFrame, CancellationToken ct);
}
