using System.Windows;
using System.Windows.Controls;
using VAP.Core.Camera;
using VAP.Core.Solution.Models;

namespace VAP.UI.Panels;

/// <summary>
/// 引擎属性面板 — 显示并编辑单个 <see cref="EngineConfig"/>。
/// </summary>
public partial class EngineConfigPanel : UserControl
{
    private EngineConfig? _config;
    private bool _loading;

    /// <summary>任意字段变更时触发（供主窗口调用 MarkDirty）</summary>
    public event EventHandler? Changed;

    public EngineConfigPanel()
    {
        InitializeComponent();
    }

    // ── 加载配置 ─────────────────────────────────────────────

    /// <summary>将指定引擎配置绑定到面板。</summary>
    public void Load(EngineConfig config, IReadOnlyList<CameraDeviceInfo> cameras)
    {
        _loading = true;
        _config  = config;

        TitleText.Text  = $"引擎 — {config.Name}";
        NameBox.Text    = config.Name;
        EnabledBox.IsChecked = config.Enabled;

        // 相机下拉
        CameraBox.Items.Clear();
        CameraBox.Items.Add(new ComboBoxItem { Content = "（未绑定）", Tag = (string?)null });
        foreach (var cam in cameras)
            CameraBox.Items.Add(new ComboBoxItem { Content = cam.Name, Tag = cam.Id });

        SelectCamera(config.CameraId);

        // 画面摘要
        ViewsSummaryList.ItemsSource = config.Views;

        _loading = false;
    }

    // ── 事件处理 ─────────────────────────────────────────────

    private void OnFieldChanged(object sender, RoutedEventArgs e) => Apply();
    private void OnFieldChanged(object sender, SelectionChangedEventArgs e) => Apply();

    private void Apply()
    {
        if (_loading || _config is null) return;

        _config.Name    = NameBox.Text;
        _config.Enabled = EnabledBox.IsChecked == true;
        _config.CameraId = SelectedCameraId();

        Changed?.Invoke(this, EventArgs.Empty);
    }

    // ── 辅助 ─────────────────────────────────────────────────

    private void SelectCamera(string? cameraId)
    {
        foreach (ComboBoxItem item in CameraBox.Items)
        {
            if ((string?)item.Tag == cameraId)
            {
                CameraBox.SelectedItem = item;
                return;
            }
        }
        if (CameraBox.Items.Count > 0)
            CameraBox.SelectedIndex = 0;
    }

    private string? SelectedCameraId()
        => (CameraBox.SelectedItem as ComboBoxItem)?.Tag as string;
}
