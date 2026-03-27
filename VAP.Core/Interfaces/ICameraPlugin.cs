using VAP.Core.Camera;

namespace VAP.Core.Interfaces;

/// <summary>
/// 相机 SDK 插件接口。一个插件对应一个相机品牌 / SDK，
/// 可枚举多个物理设备并为每个设备创建独立的运行时驱动。
///
/// <para>接入真实 SDK 的步骤：</para>
/// <list type="number">
///   <item>继承 <see cref="VAP.Core.Camera.CameraPluginBase"/>（提供通用骨架与异常保护）</item>
///   <item>重写 <see cref="EnumerateDevices"/> — 调用品牌 SDK 枚举 API，填充设备列表</item>
///   <item>重写 <see cref="CreateDevice"/> — 根据 <see cref="CameraDeviceInfo"/> 实例化品牌驱动</item>
///   <item>将编译后的 <c>VAP.Plugin.Camera.XXX.dll</c> 放入 <c>Plugins/</c> 目录，框架自动发现加载</item>
/// </list>
/// </summary>
public interface ICameraPlugin : IPlugin
{
    /// <summary>枚举本 SDK 可访问的所有物理（或模拟）设备</summary>
    IReadOnlyList<CameraDeviceInfo> EnumerateDevices();

    /// <summary>为指定设备创建运行时驱动实例（<see cref="ICameraDevice"/>）</summary>
    ICameraDevice CreateDevice(CameraDeviceInfo info);
}
