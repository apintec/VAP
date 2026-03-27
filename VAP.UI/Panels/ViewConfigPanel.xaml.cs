using System.Windows;
using System.Windows.Controls;
using VAP.Core.Camera;
using VAP.Core.Solution.Models;

namespace VAP.UI.Panels;

/// <summary>
/// 画面属性面板 — 显示并编辑单个 <see cref="ViewConfig"/>。
/// </summary>
public partial class ViewConfigPanel : UserControl
{
    private ViewConfig?   _config;
    private EngineConfig? _engine;
    private bool _loading;

    /// <summary>任意字段变更时触发（供主窗口调用 MarkDirty）</summary>
    public event EventHandler? Changed;

    public ViewConfigPanel()
    {
        InitializeComponent();
    }

    // ── 加载配置 ─────────────────────────────────────────────

    /// <summary>将指定画面配置绑定到面板。</summary>
    /// <param name="engine">父引擎配置，用于显示继承相机名称。</param>
    public void Load(ViewConfig config, EngineConfig engine, IReadOnlyList<CameraDeviceInfo> cameras)
    {
        _loading = true;
        _config  = config;
        _engine  = engine;

        TitleText.Text = $"画面 — {config.Name}";
        NameBox.Text   = config.Name;

        // 相机下拉：第一项 = "继承引擎设置 (引擎绑定的相机名)"，Tag = null
        var inheritLabel = BuildInheritLabel(engine, cameras);
        CameraBox.Items.Clear();
        CameraBox.Items.Add(new ComboBoxItem { Content = inheritLabel, Tag = (string?)null });
        foreach (var cam in cameras)
            CameraBox.Items.Add(new ComboBoxItem { Content = cam.Name, Tag = cam.Id });

        SelectCamera(config.CameraId);

        // 采集参数
        var p = config.InspectionParams;
        ExposureSlider.Value = p.ExposureUs;
        ExposureBox.Text     = p.ExposureUs.ToString();
        GainSlider.Value     = p.GainDb;
        GainBox.Text         = p.GainDb.ToString("F1");

        SelectComboByContent(TriggerModeBox, TriggerModeFromConfig(p.TriggerMode));
        SelectComboByContent(PixelFormatBox, p.PixelFormat);

        _loading = false;
    }

    // ── 事件处理 ─────────────────────────────────────────────

    private void OnFieldChanged(object sender, RoutedEventArgs e) => Apply();
    private void OnFieldChanged(object sender, SelectionChangedEventArgs e) => Apply();

    private void OnExposureSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        ExposureBox.Text = ((int)e.NewValue).ToString();
        Apply();
    }

    private void OnExposureBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;
        if (int.TryParse(ExposureBox.Text, out var v))
            ExposureSlider.Value = Math.Clamp(v, 100, 100000);
        Apply();
    }

    private void OnGainSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        GainBox.Text = e.NewValue.ToString("F1");
        Apply();
    }

    private void OnGainBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;
        if (double.TryParse(GainBox.Text, out var v))
            GainSlider.Value = Math.Clamp(v, 0, 24);
        Apply();
    }

    private void Apply()
    {
        if (_loading || _config is null) return;

        _config.Name     = NameBox.Text;
        _config.CameraId = SelectedCameraId();

        var p = _config.InspectionParams;
        if (int.TryParse(ExposureBox.Text, out var exp))    p.ExposureUs = exp;
        if (double.TryParse(GainBox.Text, out var gain))    p.GainDb     = gain;
        p.TriggerMode = ConfigTriggerMode(SelectedContent(TriggerModeBox));
        p.PixelFormat  = SelectedContent(PixelFormatBox);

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

    private static string SelectedContent(ComboBox box)
        => (box.SelectedItem as ComboBoxItem)?.Content as string ?? string.Empty;

    private static void SelectComboByContent(ComboBox box, string value)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if ((string?)item.Content == value)
            {
                box.SelectedItem = item;
                return;
            }
        }
        if (box.Items.Count > 0) box.SelectedIndex = 0;
    }

    private static string BuildInheritLabel(EngineConfig engine, IReadOnlyList<CameraDeviceInfo> cameras)
    {
        if (string.IsNullOrEmpty(engine.CameraId))
            return "继承引擎设置（未绑定）";
        var cam = cameras.FirstOrDefault(c => c.Id == engine.CameraId);
        var name = cam?.Name ?? engine.CameraId;
        return $"继承引擎设置（{name}）";
    }

    // InspectionParams stores "Software" / "Hardware" / "Continuous"
    private static string TriggerModeFromConfig(string mode) => mode switch
    {
        "Hardware"   => "硬触发",
        "Continuous" => "连续",
        _            => "软触发",
    };

    private static string ConfigTriggerMode(string display) => display switch
    {
        "硬触发" => "Hardware",
        "连续"   => "Continuous",
        _        => "Software",
    };
}
