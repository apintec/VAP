using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Interfaces;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Plugin.Camera;
using VAP.PluginHost;

namespace VAP.UI
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // ── 构建 DI 容器 ──────────────────────────────────────
            AppHost.Build(services =>
            {
                // ── 主窗口 ────────────────────────────────────────
                services.AddSingleton<MainWindow>();

                // ── 相机插件（静态注册，开发阶段直接引用 DLL）──────
                // 真实 SDK 插件请将编译好的 VAP.Plugin.Camera.XXX.dll
                // 放入 Plugins/ 目录，框架会自动发现并注册。
                services.AddSingleton<ICameraPlugin, SimulatedCameraPlugin>();

                // 示例：若需要 TCP 通讯，取消下行注释并填写地址
                // services.AddTcpClient("127.0.0.1", 5000);
            });

            // ── 发布启动日志 ──────────────────────────────────────
            AppHost.Get<IMessageBus>().Publish(new LogMessage
            {
                Source  = "App",
                Content = $"VAP 启动完成，运行目录: {AppContext.BaseDirectory}"
            });

            // ── 显示主窗口 ────────────────────────────────────────
            var mainWindow = AppHost.Get<MainWindow>();
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            AppHost.Shutdown();
            base.OnExit(e);
        }
    }
}
