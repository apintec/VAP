using VAP.Core.Interfaces;

namespace VAP.Core.Camera;

/// <summary>
/// 相机 SDK 插件抽象基类，提供通用骨架：生命周期管理、异常保护、日志钩子。
///
/// <para>
/// 接入真实相机 SDK（海康 / 大华 / 巴斯勒 / 大恒 等）时，
/// 继承此类并重写 <see cref="EnumerateDevicesCore"/> 和 <see cref="CreateDeviceCore"/>。
/// 其余通用逻辑（异常隔离、Initialize / Shutdown 钩子）由基类负责。
/// </para>
///
/// <example>
/// <code>
/// // 以海康 MvCamCtrl.NET 为例：
/// public sealed class HikVisionCameraPlugin : CameraPluginBase
/// {
///     public override string Id      => "cam.hikvision";
///     public override string Name    => "海康威视相机驱动";
///     public override string Version => "1.0.0";
///
///     public override void Initialize()
///     {
///         // MvCamCtrl.NET.MyCamera.MV_CC_Initialize_NET();
///     }
///
///     protected override IReadOnlyList&lt;CameraDeviceInfo&gt; EnumerateDevicesCore()
///     {
///         // var deviceList = new MV_CC_DEVICE_INFO_LIST();
///         // MyCamera.MV_CC_EnumDevices_NET(MV_GIGE_DEVICE | MV_USB_DEVICE, ref deviceList);
///         // 将 deviceList 转换为 CameraDeviceInfo 列表...
///         throw new NotImplementedException("请接入海康 SDK");
///     }
///
///     protected override ICameraDevice CreateDeviceCore(CameraDeviceInfo info)
///     {
///         // return new HikVisionCameraDevice(info);
///         throw new NotImplementedException("请接入海康 SDK");
///     }
/// }
/// </code>
/// </example>
/// </summary>
public abstract class CameraPluginBase : ICameraPlugin
{
    // ── IPlugin 基础属性（子类必须实现）────────────────────────────

    public abstract string Id      { get; }
    public abstract string Name    { get; }
    public abstract string Version { get; }

    // ── 生命周期（子类可选重写）─────────────────────────────────────

    /// <summary>插件加载后调用一次（可在此初始化 SDK 全局资源）</summary>
    public virtual void Initialize() { }

    /// <summary>应用退出时调用（释放 SDK 全局资源）</summary>
    public virtual void Shutdown() { }

    // ── ICameraPlugin ────────────────────────────────────────────

    /// <summary>
    /// 枚举可用设备（带异常保护，枚举失败时返回空列表而不抛出）。
    /// </summary>
    public IReadOnlyList<CameraDeviceInfo> EnumerateDevices()
    {
        try
        {
            return EnumerateDevicesCore();
        }
        catch (Exception ex)
        {
            OnEnumerateError(ex);
            return Array.Empty<CameraDeviceInfo>();
        }
    }

    /// <summary>创建设备驱动实例</summary>
    public ICameraDevice CreateDevice(CameraDeviceInfo info)
        => CreateDeviceCore(info);

    // ── 模板方法（子类必须实现）─────────────────────────────────────

    /// <summary>
    /// 调用 SDK 枚举 API，返回可用设备列表。
    /// 枚举出错时抛异常即可，基类会自动捕获并返回空列表。
    /// </summary>
    protected abstract IReadOnlyList<CameraDeviceInfo> EnumerateDevicesCore();

    /// <summary>
    /// 根据设备描述创建对应的运行时驱动实例（<see cref="ICameraDevice"/>）。
    /// </summary>
    protected abstract ICameraDevice CreateDeviceCore(CameraDeviceInfo info);

    // ── 可选扩展点 ────────────────────────────────────────────────

    /// <summary>枚举出错时的回调（默认静默；子类可重写以写日志）</summary>
    protected virtual void OnEnumerateError(Exception ex)
    {
        // 默认：静默忽略，避免插件异常崩溃宿主
        // 子类可重写：LogService.Warn($"[{Name}] 枚举失败: {ex.Message}");
    }
}
