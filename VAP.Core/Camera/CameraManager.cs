using VAP.Core.Imaging;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;

namespace VAP.Core.Camera;

/// <summary>
/// 相机管理器：枚举设备、管理连接、控制采集，
/// 并将每一帧通过 <see cref="IMessageBus"/> 发布为 <see cref="CameraFrameMessage"/>。
/// </summary>
public sealed class CameraManager
{
    private readonly IMessageBus _bus;
    private ICameraDevice?       _active;
    private CancellationTokenSource? _liveCts;
    private Task?                    _liveTask;

    // ── 状态属性 ─────────────────────────────────────────────────

    /// <summary>当前活动相机（未连接时为 null）</summary>
    public ICameraDevice? Active => _active;

    /// <summary>是否正在连续采集</summary>
    public bool IsLive => _liveCts is { IsCancellationRequested: false };

    /// <summary>连接、断开或采集状态变化时触发（可在任意线程）</summary>
    public event EventHandler? StateChanged;

    // ── 构造 ─────────────────────────────────────────────────────

    public CameraManager(IMessageBus bus) => _bus = bus;

    // ── 枚举 ─────────────────────────────────────────────────────

    /// <summary>
    /// 枚举可用相机。当前始终返回一个模拟相机；
    /// 后续可在此处调用真实 SDK（GigE/USB3）枚举。
    /// </summary>
    public IReadOnlyList<CameraDeviceInfo> Enumerate()
    {
        var list = new List<CameraDeviceInfo>
        {
            new() { Id = "SIM_01", Name = "模拟相机 #1",
                    DeviceClass = "Simulated", ConnectionString = "sim://0" }
        };
        // TODO: enumerate real cameras via SDK
        return list;
    }

    // ── 连接 / 断开 ───────────────────────────────────────────────

    /// <summary>连接指定描述符对应的相机（会先断开当前相机）</summary>
    public async Task<bool> ConnectAsync(CameraDeviceInfo info)
    {
        await DisconnectAsync();

        _active = CreateDevice(info);
        _active.StateChanged += (_, _) => StateChanged?.Invoke(this, EventArgs.Empty);

        var ok = await _active.ConnectAsync();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return ok;
    }

    /// <summary>断开当前相机（先停止连续采集）</summary>
    public async Task DisconnectAsync()
    {
        await StopContinuousAsync();
        if (_active != null)
        {
            await _active.DisconnectAsync();
            _active = null;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // ── 单拍 ─────────────────────────────────────────────────────

    /// <summary>采集单帧并通过消息总线发布，返回帧数据（可为 null）</summary>
    public async Task<CameraFrame?> GrabOnceAsync()
    {
        if (_active?.IsConnected != true) return null;
        var frame = await _active.GrabFrameAsync();
        if (frame != null) PublishFrame(frame);
        return frame;
    }

    // ── 连续采集 ─────────────────────────────────────────────────

    /// <summary>启动连续采集（自动停止上一次连续采集）</summary>
    public async Task StartContinuousAsync()
    {
        if (_active?.IsConnected != true) return;
        await StopContinuousAsync();

        _liveCts  = new CancellationTokenSource();
        var ct    = _liveCts.Token;
        _liveTask = Task.Run(() => _active.StartContinuousAsync(PublishFrame, ct), ct);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>停止连续采集</summary>
    public async Task StopContinuousAsync()
    {
        if (_liveCts == null) return;
        _liveCts.Cancel();
        try
        {
            if (_liveTask != null) await _liveTask;
        }
        catch { /* 已取消，忽略 */ }
        finally
        {
            _liveCts.Dispose();
            _liveCts  = null;
            _liveTask = null;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // ── 参数快捷设置 ─────────────────────────────────────────────

    public void ApplyExposure(double us)
    { if (_active != null) _active.ExposureUs = us; }

    public void ApplyGain(double db)
    { if (_active != null) _active.GainDb = db; }

    // ── 内部辅助 ─────────────────────────────────────────────────

    private void PublishFrame(CameraFrame frame)
    {
        var cameraId = _active?.Id ?? string.Empty;

        // 发布高层图像数据模型（算法、UI 订阅）
        var imageData = frame.ToImageData(cameraId);
        _bus.Publish(new ImageDataMessage { Image = imageData });

        // 同时保留低层帧消息（外部插件 / 兼容订阅者）
        _bus.Publish(new CameraFrameMessage
        {
            CameraId    = cameraId,
            FrameData   = frame.Data,
            Width       = frame.Width,
            Height      = frame.Height,
            FrameIndex  = frame.FrameIndex,
            PixelFormat = frame.PixelFormat.ToString()
        });
    }

    private static ICameraDevice CreateDevice(CameraDeviceInfo info)
        => new SimulatedCamera(info.Id, info.Name);
}
