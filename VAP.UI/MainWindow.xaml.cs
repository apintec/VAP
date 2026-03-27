using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;

namespace VAP.UI
{
    public partial class MainWindow : Window
    {
        private RunState _runState = RunState.Stopped;

        public MainWindow()
        {
            InitializeComponent();
            Width  = SystemParameters.PrimaryScreenWidth  * 0.9;
            Height = SystemParameters.PrimaryScreenHeight * 0.9;
        }

        // ─────────────────────────── 文件 ───────────────────────────

        private void OnNewSolution(object sender, ExecutedRoutedEventArgs e)
        {
            // TODO: 打开新建解决方案向导
            SetStatus("新建解决方案...");
        }

        private void OnOpenSolution(object sender, ExecutedRoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "打开解决方案",
                Filter = "VAP 解决方案 (*.vap)|*.vap|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
                SetStatus($"已打开: {dlg.FileName}");
        }

        private void OnNewEngine(object sender, ExecutedRoutedEventArgs e)
        {
            // TODO: 打开新建引擎对话框
            SetStatus("新建引擎...");
        }

        private void OnExit(object sender, RoutedEventArgs e) => Close();

        // ─────────────────────────── 视图 ───────────────────────────

        private void OnResetLayout(object sender, RoutedEventArgs e)
        {
            MenuViewSolution.IsChecked  = true;
            MenuViewDevice.IsChecked    = true;
            MenuViewAlgorithm.IsChecked = true;
            MenuViewControl.IsChecked   = true;
            SetStatus("布局已重置");
        }

        // ─────────────────────────── 运行 ───────────────────────────

        private void CanRun(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState == RunState.Stopped || _runState == RunState.Paused;

        private void CanPause(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState == RunState.Running || _runState == RunState.Debug;

        private void CanStop(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState != RunState.Stopped;

        private void OnAutoRun(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Running;
            UpdateRunState("▶ 运行中", System.Windows.Media.Brushes.Green);
        }

        private void OnDebugMode(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Debug;
            UpdateRunState("⚙ 调试中", System.Windows.Media.Brushes.DarkOrange);
        }

        private void OnPause(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Paused;
            UpdateRunState("⏸ 已暂停", System.Windows.Media.Brushes.DarkOrange);
        }

        private void OnStop(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Stopped;
            UpdateRunState("■ 停止", System.Windows.Media.Brushes.Red);
        }

        // ─────────────────────────── 插件 ───────────────────────────

        private void OnPluginManager(object sender, RoutedEventArgs e)
        {
            // TODO: 打开插件管理器窗口
            SetStatus("插件管理器 (待实现)");
        }

        // ─────────────────────────── 窗口 ───────────────────────────

        private void OnWindowCascade(object sender, RoutedEventArgs e)  => SetStatus("层叠窗口 (待实现)");
        private void OnWindowTileH(object sender, RoutedEventArgs e)    => SetStatus("水平平铺 (待实现)");
        private void OnWindowTileV(object sender, RoutedEventArgs e)    => SetStatus("垂直平铺 (待实现)");

        // ─────────────────────────── 帮助 ───────────────────────────

        private void OnHelp(object sender, RoutedEventArgs e)
        {
            // TODO: 打开帮助文档
            SetStatus("帮助文档 (待实现)");
        }

        private void OnAbout(object sender, ExecutedRoutedEventArgs e)
        {
            MessageBox.Show(
                "VAP - 视觉算法平台\n版本: 1.0.0\n\n苏州元数制导智能科技有限公司",
                "关于 VAP",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        // ─────────────────────────── 辅助 ───────────────────────────

        private void SetStatus(string msg) => StatusText.Text = msg;

        private void UpdateRunState(string text, System.Windows.Media.Brush color)
        {
            RunStateText.Text       = text;
            RunStateText.Foreground = color;
            SetStatus(text);
        }
    }

    internal enum RunState { Stopped, Running, Debug, Paused }
}
