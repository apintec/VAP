using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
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
                // 注册 MainWindow 本身，方便后续通过 DI 注入依赖
                services.AddSingleton<MainWindow>();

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
