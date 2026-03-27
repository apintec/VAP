using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace VAP.UI
{
    public partial class MainWindow : Window
    {
        private RunState _runState = RunState.Stopped;
        private double _zoomFactor = 1.0;

        public MainWindow()
        {
            InitializeComponent();
            Width  = SystemParameters.PrimaryScreenWidth  * 0.9;
            Height = SystemParameters.PrimaryScreenHeight * 0.9;
            AddLog("系统启动");
        }

        // ─────────────────────────── 文件 ───────────────────────────

        private void OnNewSolution(object sender, ExecutedRoutedEventArgs e)
        {
            SetStatus("新建解决方案...");
            AddLog("新建解决方案");
        }

        private void OnOpenSolution(object sender, ExecutedRoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "打开解决方案",
                Filter = "VAP 解决方案 (*.vap)|*.vap|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                SetStatus($"已打开: {System.IO.Path.GetFileName(dlg.FileName)}");
                AddLog($"打开解决方案: {dlg.FileName}");
            }
        }

        private void OnNewEngine(object sender, ExecutedRoutedEventArgs e)
        {
            SetStatus("新建引擎...");
            AddLog("新建引擎");
        }

        private void OnExit(object sender, RoutedEventArgs e) => Close();

        // ─────────────────────────── 视图 ───────────────────────────

        private void OnResetLayout(object sender, RoutedEventArgs e)
        {
            MenuViewSolution.IsChecked  = true;
            MenuViewDevice.IsChecked    = true;
            MenuViewAlgorithm.IsChecked = true;
            MenuViewControl.IsChecked   = true;
            LeftColumn.Width  = new System.Windows.GridLength(260);
            RightColumn.Width = new System.Windows.GridLength(310);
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
            AddLog("自动运行启动");
        }

        private void OnDebugMode(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Debug;
            UpdateRunState("⚙ 调试中", System.Windows.Media.Brushes.DarkOrange);
            AddLog("进入调试模式");
        }

        private void OnPause(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Paused;
            UpdateRunState("⏸ 已暂停", System.Windows.Media.Brushes.DarkOrange);
            AddLog("已暂停");
        }

        private void OnStop(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Stopped;
            UpdateRunState("■ 停止", System.Windows.Media.Brushes.Red);
            AddLog("已停止");
        }

        // ─────────────────────────── 插件 ───────────────────────────

        private void OnPluginManager(object sender, RoutedEventArgs e)
        {
            SetStatus("插件管理器 (待实现)");
            AddLog("打开插件管理器");
        }

        // ─────────────────────────── 窗口 ───────────────────────────

        private void OnWindowCascade(object sender, RoutedEventArgs e)  => SetStatus("层叠窗口 (待实现)");
        private void OnWindowTileH(object sender, RoutedEventArgs e)    => SetStatus("水平平铺 (待实现)");
        private void OnWindowTileV(object sender, RoutedEventArgs e)    => SetStatus("垂直平铺 (待实现)");

        // ─────────────────────────── 帮助 ───────────────────────────

        private void OnHelp(object sender, RoutedEventArgs e) => SetStatus("帮助文档 (待实现)");

        private void OnAbout(object sender, ExecutedRoutedEventArgs e)
        {
            MessageBox.Show(
                "VAP - 视觉算法平台\n版本: 1.0.0\n\n苏州元数制导智能科技有限公司",
                "关于 VAP", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ─────────────────────────── 图像预览 ───────────────────────────

        private void OnGrabOnce(object sender, RoutedEventArgs e)
        {
            SetStatus("单次采集...");
            AddLog("单拍");
        }

        private void OnLiveToggle(object sender, RoutedEventArgs e)
        {
            SetStatus("连拍切换...");
            AddLog("连拍切换");
        }

        private void OnOpenLocalImage(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title  = "打开图像",
                Filter = "图像文件 (*.bmp;*.jpg;*.png;*.tif)|*.bmp;*.jpg;*.jpeg;*.png;*.tif;*.tiff|所有文件|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                var bmp = new BitmapImage(new Uri(dlg.FileName));
                PreviewImage.Source = bmp;
                ImageSizeText.Text  = $"尺寸: {bmp.PixelWidth}×{bmp.PixelHeight}";
                _zoomFactor = 1.0;
                ImageZoomText.Text  = "缩放: 100%";
                CheckerBoard.Width  = bmp.PixelWidth;
                CheckerBoard.Height = bmp.PixelHeight;
                SetStatus($"已加载: {System.IO.Path.GetFileName(dlg.FileName)}");
                AddLog($"打开图像: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 打开图像失败: {ex.Message}");
            }
        }

        private void OnFitImage(object sender, RoutedEventArgs e)
        {
            if (PreviewImage.Source == null) return;
            PreviewImage.Width  = double.NaN;
            PreviewImage.Height = double.NaN;
            PreviewImage.Stretch = System.Windows.Media.Stretch.Uniform;
            ImageZoomText.Text  = "缩放: 适应";
        }

        private void OnActualSize(object sender, RoutedEventArgs e)
        {
            if (PreviewImage.Source is BitmapSource bmp)
            {
                PreviewImage.Width  = bmp.PixelWidth;
                PreviewImage.Height = bmp.PixelHeight;
                PreviewImage.Stretch = System.Windows.Media.Stretch.None;
                _zoomFactor = 1.0;
                ImageZoomText.Text  = "缩放: 100%";
            }
        }

        private void OnImageMouseMove(object sender, MouseEventArgs e)
        {
            if (PreviewImage.Source is not BitmapSource bmp) return;
            var pt = e.GetPosition(PreviewImage);
            int x = (int)(pt.X / PreviewImage.ActualWidth  * bmp.PixelWidth);
            int y = (int)(pt.Y / PreviewImage.ActualHeight * bmp.PixelHeight);
            if (x >= 0 && x < bmp.PixelWidth && y >= 0 && y < bmp.PixelHeight)
                ImageCoordText.Text = $"坐标: ({x}, {y})";
        }

        // ─────────────────────────── 相机参数 ───────────────────────────

        private void OnExposureChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => ExposureBox.Text = ((int)e.NewValue).ToString();

        private void OnGainChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => GainBox.Text = e.NewValue.ToString("F1");

        private void OnFreqChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => FreqBox.Text = ((int)e.NewValue).ToString();

        private void OnApplyCameraParams(object sender, RoutedEventArgs e)
        {
            AddLog($"应用相机参数 — 曝光:{ExposureBox.Text}μs  增益:{GainBox.Text}dB  频率:{FreqBox.Text}Hz");
            SetStatus("相机参数已应用");
        }

        // ─────────────────────────── 算法 ───────────────────────────

        private void OnLoadAlgorithm(object sender, RoutedEventArgs e)
        {
            AddLog("加载算法 (待实现)");
        }

        private void OnRemoveAlgorithm(object sender, RoutedEventArgs e)
        {
            if (AlgorithmList.SelectedItem != null)
            {
                AddLog($"移除算法: {AlgorithmList.SelectedItem}");
                AlgorithmList.Items.Remove(AlgorithmList.SelectedItem);
            }
        }

        // ─────────────────────────── 日志 ───────────────────────────

        private void OnClearLog(object sender, RoutedEventArgs e) => LogList.Items.Clear();

        private void AddLog(string msg)
        {
            var entry = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}";
            LogList.Items.Add(entry);
            LogList.ScrollIntoView(entry);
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
