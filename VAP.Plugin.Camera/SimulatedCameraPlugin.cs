using VAP.Core.Camera;

namespace VAP.Plugin.Camera;

/// <summary>
/// 模拟相机插件（开发 / 测试 / 演示用）。
/// 枚举 4 个虚拟设备，覆盖 Mono8 / RGB24 × 多种测试图案，
/// 无需任何硬件即可验证图像处理管道。
///
/// <para>
/// 本插件同时演示如何接入真实 SDK：
/// 参见 <see cref="CameraPluginBase"/> 基类注释中的代码示例。
/// </para>
/// </summary>
public sealed class SimulatedCameraPlugin : CameraPluginBase
{
    public override string Id      => "cam.simulated";
    public override string Name    => "模拟相机驱动 (Simulated)";
    public override string Version => "2.0.0";

    // ── 设备枚举 ─────────────────────────────────────────────────

    protected override IReadOnlyList<CameraDeviceInfo> EnumerateDevicesCore()
        =>
        [
            new() { Id = "SIM_MONO_MOVING",   Name = "模拟 Mono8 — 运动目标",
                    DeviceClass = "Simulated", ConnectionString = "sim://mono/moving" },

            new() { Id = "SIM_MONO_CHECKER",  Name = "模拟 Mono8 — 棋盘格",
                    DeviceClass = "Simulated", ConnectionString = "sim://mono/checker" },

            new() { Id = "SIM_RGB_MOVING",    Name = "模拟 RGB24 — 运动目标",
                    DeviceClass = "Simulated", ConnectionString = "sim://rgb/moving" },

            new() { Id = "SIM_RGB_GRADIENT",  Name = "模拟 RGB24 — 彩色渐变",
                    DeviceClass = "Simulated", ConnectionString = "sim://rgb/gradient" },
        ];

    // ── 设备创建 ─────────────────────────────────────────────────

    protected override ICameraDevice CreateDeviceCore(CameraDeviceInfo info)
    {
        var cs     = info.ConnectionString;   // e.g. "sim://rgb/gradient"
        bool isRgb = cs.Contains("/rgb/");

        var pattern = cs switch
        {
            _ when cs.EndsWith("/checker")  => SimulatedPattern.Checkerboard,
            _ when cs.EndsWith("/gradient") => SimulatedPattern.Gradient,
            _ when cs.EndsWith("/grid")     => SimulatedPattern.Grid,
            _                               => SimulatedPattern.MovingTarget,
        };

        return new SimulatedCamera(info.Id, info.Name)
        {
            PixelFormat = isRgb ? CameraPixelFormat.Rgb24 : CameraPixelFormat.Mono8,
            Pattern     = pattern,
        };
    }
}
