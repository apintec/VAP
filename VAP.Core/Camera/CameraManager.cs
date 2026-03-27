using VAP.Core.Imaging;
using VAP.Core.Interfaces;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;

namespace VAP.Core.Camera;

/// <summary>
/// 相机管理器：汇聚所有已注册 <see cref="ICameraPlugin"/> 的设备枚举，
/// 管理单台活动相机的连接 / 采集生命周期，
/// 并将每一帧通过 <see cref="IMessageBus"/> 发布为 <see cref="ImageDataMessage"/>。
/// </summary>
public sealed class CameraManager
{
    private readonly IMessageBus          _bus;
    private readonly List<ICameraPlugin>  _plugins;
    private ICameraDevice?                _active;
    private CancellationTokenSource?      _liveCts;
    private Task?                         _liveTask;

    // ── 状态属性 ─────────────────────────────────────────────────

    /// <summary>当前活动相机（未连接时为 null）</summary>
    public ICameraDevice? Active => _active;

    /// <summary>是否正在连续采集</summary>
    public bool IsLive => _liveCts is { IsCancellationRequested: false };

    /// <summary>连接、断开或采集状态变化时触发（可在任意线程）</summary>
    public event EventHandler? StateChanged;

    // ── 构造 ─────────────────────────────────────────────────────

    /// <param name="bus">消息总线</param>
    /// <param name="plugins">
    /// DI 注入的相机插件集合（空集合 = 仅内置模拟相机）。
    /// DLL 动态加载的插件通过 <see cref="RegisterPlugin"/> 追加。
    /// </param>
    public CameraManager(IMessageBus bus, IEnumerable<ICameraPlugin> plugins)
    {
        _bus     = bus;
        _plugins = plugins.ToList();
    }

    // ── 插件管理 ─────────────────────────────────────────────────

    /// <summary>
    /// 在运行时注册相机插件（供 DLL 动态加载路径调用）。
    /// DI 静态注册的插件已在构造时传入，无需再调用此方法。
    /// </summary>
    public void RegisterPlugin(ICameraPlugin plugin)
    {
        if (!_plugins.Contains(plugin))
            _plugins.Add(plugin);
    }

    // ── 枚举 ─────────────────────────────────────────────────────

    /// <summary>
    /// 汇聚所有插件的设备列表。
    /// 若无任何插件注册，则返回内置 Mono8 运动目标模拟相机作为默认设备。
    /// </summary>
    public IReadOnlyList<CameraDeviceInfo> Enumerate()
    {
        var list = new List<CameraDeviceInfo>();
        foreach (var plugin in _plugins)
            list.AddRange(plugin.EnumerateDevices());   // 插件内已做异常保护

        // 没有任何插件 → 返回内置默认模拟相机（保证 UI 始终有设备可选）
        if (list.Count == 0)
            list.Add(new CameraDeviceInfo
            {
                Id               = "SIM_BUILTIN",
                Name             = "内置模拟相机",
                DeviceClass      = "Simulated",
                ConnectionString = "builtin://sim"
            });

        return list;
    }

    // ── 连接 / 断开 ───────────────────────────────────────────────

    /// <summary>连接指定描述符对应的相机（先断开当前相机）</summary>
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
        try   { if (_liveTask != null) await _liveTask; }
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

    public void ApplyExposure(double us) { if (_active != null) _active.ExposureUs = us; }
    public void ApplyGain(double db)     { if (_active != null) _active.GainDb     = db; }

    // ── 内部辅助 ─────────────────────────────────────────────────

    private void PublishFrame(CameraFrame frame)
    {
        var cameraId  = _active?.Id ?? string.Empty;
        var imageData = frame.ToImageData(cameraId);
        _bus.Publish(new ImageDataMessage { Image = imageData });

        // 兼容旧订阅者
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

    /// <summary>
    /// 根据设备描述从插件创建驱动实例。
    /// 若无插件认领该设备，则回退到内置模拟相机。
    /// </summary>
    private ICameraDevice CreateDevice(CameraDeviceInfo info)
    {
        foreach (var plugin in _plugins)
        {
            var devices = plugin.EnumerateDevices();
            if (devices.Any(d => d.Id == info.Id))
                return plugin.CreateDevice(info);
        }
        // 内置回退（builtin:// 或找不到插件时）
        return new SimulatedCamera(info.Id, info.Name);
    }
}
