using Microsoft.Extensions.DependencyInjection;
using VAP.Algorithm;
using VAP.Algorithm.DependencyInjection;
using VAP.Communication.DependencyInjection;
using VAP.Core.Camera;
using VAP.Core.DependencyInjection;
using VAP.Core.Interfaces;
using VAP.Core.Services;
using VAP.VisionEngine.DependencyInjection;

namespace VAP.PluginHost;

/// <summary>
/// 应用组合根 — 构建并持有全局 DI 容器。
/// 在 App.xaml.cs 的最早期调用 AppHost.Build() 完成初始化。
/// </summary>
public static class AppHost
{
    private static IServiceProvider? _services;

    /// <summary>全局服务提供者（Build 之后可用）</summary>
    public static IServiceProvider Services
        => _services ?? throw new InvalidOperationException("AppHost 尚未初始化，请先调用 Build()。");

    /// <summary>
    /// 构建 DI 容器，注册所有模块服务和插件。
    /// </summary>
    /// <param name="configure">宿主可追加注册（如具体相机、通讯地址等）</param>
    public static IServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();

        // ── 核心模块 ──────────────────────────────────────────
        services.AddVapCore();          // IMessageBus
        services.AddVapAlgorithm();     // AlgorithmFactory
        services.AddVapVisionEngine();  // IVisionEngine 集合
        services.AddVapCommunication(); // ICommunication 集合

        // ── 插件宿主 ──────────────────────────────────────────
        services.AddSingleton<PluginLoader>();

        // ── 宿主自定义注册 ─────────────────────────────────────
        configure?.Invoke(services);

        _services = services.BuildServiceProvider();

        // ── 注册内置算法 ──────────────────────────────────────────
        AlgorithmServiceExtensions.RegisterDefaults(_services.GetRequiredService<AlgorithmFactory>());

        // ── 激活检测数据记录服务（触发构造函数中的消息总线订阅）────
        _ = _services.GetRequiredService<InspectionDataRecorder>();

        // ── 加载 Plugins/ 目录中的插件 DLL ────────────────────────
        var loader    = _services.GetRequiredService<PluginLoader>();
        var pluginDir = Path.Combine(AppContext.BaseDirectory, "Plugins");
        loader.LoadFromDirectory(pluginDir);
        loader.InitializeAll();

        // ── 将 DLL 加载的相机插件注册到 CameraManager ─────────────
        // （DI 静态注册的插件已在构造时注入；DLL 插件需动态追加）
        var cameraManager = _services.GetRequiredService<CameraManager>();
        foreach (var plugin in loader.Plugins.Values.OfType<ICameraPlugin>())
            cameraManager.RegisterPlugin(plugin);

        return _services;
    }

    /// <summary>快捷获取服务（等价于 Services.GetRequiredService&lt;T&gt;()）</summary>
    public static T Get<T>() where T : notnull
        => Services.GetRequiredService<T>();

    /// <summary>应用退出时调用，关闭所有插件并释放容器</summary>
    public static void Shutdown()
    {
        if (_services is null) return;
        try { Get<PluginLoader>().ShutdownAll(); } catch { /* ignore */ }
        (_services as IDisposable)?.Dispose();
        _services = null;
    }
}
