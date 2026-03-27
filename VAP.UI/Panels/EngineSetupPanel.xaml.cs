using System.Windows;
using System.Windows.Controls;
using VAP.Core.Camera;
using VAP.Core.Solution.Models;

namespace VAP.UI.Panels;

/// <summary>
/// 引擎配置面板 — 提供引擎列表管理、画面列表管理（增删改）、
/// 画面与相机绑定以及检测参数（含算法链）配置。
/// </summary>
public partial class EngineSetupPanel : UserControl
{
    // ── 数据上下文 ────────────────────────────────────────────
    private List<EngineConfig>       _engines   = new();
    private IReadOnlyList<CameraDeviceInfo> _cameras = Array.Empty<CameraDeviceInfo>();
    private IReadOnlyList<string>    _algoIds   = Array.Empty<string>();

    // 当前选中项
    private EngineConfig? _selectedEngine;
    private ViewConfig?   _selectedView;
    private AlgorithmEntry? _selectedAlgo;

    // 防止 UI 事件回写循环
    private bool _loading;

    // ── 事件 ─────────────────────────────────────────────────

    /// <summary>任何字段值变更（调用方应调用 MarkDirty）</summary>
    public event EventHandler? Changed;

    /// <summary>结构变更（增删引擎/画面/算法），调用方应额外刷新树 + 重建引擎运行时</summary>
    public event EventHandler? StructureChanged;

    // ── 构造 ─────────────────────────────────────────────────

    public EngineSetupPanel()
    {
        InitializeComponent();
    }

    // ── 公共加载接口 ──────────────────────────────────────────

    /// <summary>
    /// 加载解决方案数据到面板。
    /// </summary>
    /// <param name="engines">引擎列表（直接持有引用，编辑会修改原对象）</param>
    /// <param name="cameras">当前枚举到的相机列表</param>
    /// <param name="algoIds">已注册的算法 ID 列表</param>
    public void Load(List<EngineConfig> engines,
                     IReadOnlyList<CameraDeviceInfo> cameras,
                     IEnumerable<string> algoIds)
    {
        _engines  = engines;
        _cameras  = cameras;
        _algoIds  = algoIds.ToList();

        RefreshEngineList(keepSelection: false);
    }

    // ── 引擎列表刷新 ──────────────────────────────────────────

    private void RefreshEngineList(bool keepSelection)
    {
        var prevId = _selectedEngine?.Id;

        _loading = true;
        EngineList.ItemsSource = null;
        EngineList.ItemsSource = _engines;
        _loading = false;

        if (keepSelection && prevId is not null)
        {
            var engine = _engines.FirstOrDefault(e => e.Id == prevId);
            EngineList.SelectedItem = engine;
        }
        else
        {
            EngineList.SelectedIndex = _engines.Count > 0 ? 0 : -1;
        }
    }

    // ── 引擎选中 ─────────────────────────────────────────────

    private void OnEngineSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedEngine = EngineList.SelectedItem as EngineConfig;

        if (_selectedEngine is null)
        {
            EngineDetailBorder.Visibility = Visibility.Collapsed;
            ViewsGrid.Visibility          = Visibility.Collapsed;
            return;
        }

        EngineDetailBorder.Visibility = Visibility.Visible;
        ViewsGrid.Visibility          = Visibility.Visible;

        LoadEngineDetail(_selectedEngine);
        RefreshViewList(keepSelection: false);
    }

    private void LoadEngineDetail(EngineConfig engine)
    {
        _loading = true;

        EngineNameBox.Text          = engine.Name;
        EngineEnabledBox.IsChecked  = engine.Enabled;

        // 相机下拉
        EngineCameraBox.Items.Clear();
        EngineCameraBox.Items.Add(new ComboBoxItem { Content = "（未绑定）", Tag = (string?)null });
        foreach (var cam in _cameras)
            EngineCameraBox.Items.Add(new ComboBoxItem { Content = cam.Name, Tag = cam.Id });
        SelectComboById(EngineCameraBox, engine.CameraId);

        _loading = false;
    }

    // ── 引擎字段变更 ──────────────────────────────────────────

    private void OnEngineFieldChanged(object sender, RoutedEventArgs e) => ApplyEngine();
    private void OnEngineFieldChanged(object sender, SelectionChangedEventArgs e) => ApplyEngine();

    private void ApplyEngine()
    {
        if (_loading || _selectedEngine is null) return;

        _selectedEngine.Name    = EngineNameBox.Text;
        _selectedEngine.Enabled = EngineEnabledBox.IsChecked == true;
        _selectedEngine.CameraId = SelectedTagString(EngineCameraBox);

        // 刷新列表以反映名称变更
        _loading = true;
        EngineList.Items.Refresh();
        _loading = false;

        RaiseChanged();
    }

    // ── 引擎增删 ─────────────────────────────────────────────

    private void OnAddEngine(object sender, RoutedEventArgs e)
    {
        var engine = new EngineConfig { Name = $"引擎{_engines.Count + 1}" };
        _engines.Add(engine);
        RefreshEngineList(keepSelection: false);
        EngineList.SelectedItem = engine;
        RaiseStructureChanged();
    }

    private void OnDeleteEngine(object sender, RoutedEventArgs e)
    {
        if (_selectedEngine is null) return;
        if (MessageBox.Show(Window.GetWindow(this),
                $"确认删除引擎「{_selectedEngine.Name}」及其所有画面？",
                "删除引擎", MessageBoxButton.YesNo, MessageBoxImage.Warning)
            != MessageBoxResult.Yes) return;

        _engines.Remove(_selectedEngine);
        _selectedEngine = null;
        RefreshEngineList(keepSelection: false);
        RaiseStructureChanged();
    }

    // ── 画面列表刷新 ──────────────────────────────────────────

    private void RefreshViewList(bool keepSelection)
    {
        var prevId = _selectedView?.Id;

        _loading = true;
        ViewList.ItemsSource = null;
        ViewList.ItemsSource = _selectedEngine?.Views;
        _loading = false;

        if (keepSelection && prevId is not null && _selectedEngine is not null)
        {
            var view = _selectedEngine.Views.FirstOrDefault(v => v.Id == prevId);
            ViewList.SelectedItem = view;
        }
        else
        {
            ViewList.SelectedIndex = (_selectedEngine?.Views.Count ?? 0) > 0 ? 0 : -1;
        }
    }

    // ── 画面选中 ─────────────────────────────────────────────

    private void OnViewSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedView = ViewList.SelectedItem as ViewConfig;

        if (_selectedView is null)
        {
            ViewDetailBorder.Visibility = Visibility.Collapsed;
            return;
        }

        ViewDetailBorder.Visibility = Visibility.Visible;
        LoadViewDetail(_selectedView);
    }

    private void LoadViewDetail(ViewConfig view)
    {
        _loading = true;

        ViewNameBox.Text = view.Name;

        // 相机下拉（第一项"继承引擎设置"）
        ViewCameraBox.Items.Clear();
        var inheritLabel = BuildInheritLabel(_selectedEngine, _cameras);
        ViewCameraBox.Items.Add(new ComboBoxItem { Content = inheritLabel, Tag = (string?)null });
        foreach (var cam in _cameras)
            ViewCameraBox.Items.Add(new ComboBoxItem { Content = cam.Name, Tag = cam.Id });
        SelectComboById(ViewCameraBox, view.CameraId);

        // 采集参数
        var p = view.InspectionParams;
        ExposureSlider.Value = Math.Clamp(p.ExposureUs, 100, 100_000);
        ExposureBox.Text     = p.ExposureUs.ToString();
        GainSlider.Value     = Math.Clamp(p.GainDb, 0, 24);
        GainBox.Text         = p.GainDb.ToString("F1");

        SelectComboByTag(TriggerModeBox, p.TriggerMode);
        SelectComboByContent(PixelFormatBox, p.PixelFormat);

        // 算法链
        RefreshAlgoChain(keepSelection: false);

        _loading = false;
    }

    // ── 画面字段变更 ──────────────────────────────────────────

    private void OnViewFieldChanged(object sender, RoutedEventArgs e) => ApplyView();
    private void OnViewFieldChanged(object sender, SelectionChangedEventArgs e) => ApplyView();

    private void ApplyView()
    {
        if (_loading || _selectedView is null) return;

        _selectedView.Name     = ViewNameBox.Text;
        _selectedView.CameraId = SelectedTagString(ViewCameraBox);

        var p = _selectedView.InspectionParams;
        p.TriggerMode = (TriggerModeBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "Software";
        p.PixelFormat = (PixelFormatBox.SelectedItem as ComboBoxItem)?.Content as string ?? "Mono8";

        _loading = true;
        ViewList.Items.Refresh();
        _loading = false;

        RaiseChanged();
    }

    // ── 曝光滑条/文本框联动 ───────────────────────────────────

    private bool _syncingExposure;
    private bool _syncingGain;

    private void OnExposureSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _syncingExposure) return;
        _syncingExposure = true;
        var v = (int)ExposureSlider.Value;
        ExposureBox.Text = v.ToString();
        if (_selectedView is not null) _selectedView.InspectionParams.ExposureUs = v;
        _syncingExposure = false;
        RaiseChanged();
    }

    private void OnExposureBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _syncingExposure) return;
        if (!int.TryParse(ExposureBox.Text, out var v)) return;
        _syncingExposure = true;
        ExposureSlider.Value = Math.Clamp(v, 100, 100_000);
        if (_selectedView is not null) _selectedView.InspectionParams.ExposureUs = v;
        _syncingExposure = false;
        RaiseChanged();
    }

    private void OnGainSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _syncingGain) return;
        _syncingGain = true;
        var v = GainSlider.Value;
        GainBox.Text = v.ToString("F1");
        if (_selectedView is not null) _selectedView.InspectionParams.GainDb = v;
        _syncingGain = false;
        RaiseChanged();
    }

    private void OnGainBoxChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _syncingGain) return;
        if (!double.TryParse(GainBox.Text, out var v)) return;
        _syncingGain = true;
        GainSlider.Value = Math.Clamp(v, 0, 24);
        if (_selectedView is not null) _selectedView.InspectionParams.GainDb = v;
        _syncingGain = false;
        RaiseChanged();
    }

    // ── 画面增删/移位 ─────────────────────────────────────────

    private void OnAddView(object sender, RoutedEventArgs e)
    {
        if (_selectedEngine is null) return;
        var view = new ViewConfig { Name = $"画面{_selectedEngine.Views.Count + 1}" };
        _selectedEngine.Views.Add(view);
        RefreshViewList(keepSelection: false);
        ViewList.SelectedItem = view;
        RaiseStructureChanged();
    }

    private void OnDeleteView(object sender, RoutedEventArgs e)
    {
        if (_selectedEngine is null || _selectedView is null) return;
        if (MessageBox.Show(Window.GetWindow(this),
                $"确认删除画面「{_selectedView.Name}」？",
                "删除画面", MessageBoxButton.YesNo, MessageBoxImage.Warning)
            != MessageBoxResult.Yes) return;

        _selectedEngine.Views.Remove(_selectedView);
        _selectedView = null;
        RefreshViewList(keepSelection: false);

        _loading = true;
        EngineList.Items.Refresh();
        _loading = false;

        RaiseStructureChanged();
    }

    private void OnMoveViewUp(object sender, RoutedEventArgs e)   => MoveView(-1);
    private void OnMoveViewDown(object sender, RoutedEventArgs e) => MoveView(+1);

    private void MoveView(int delta)
    {
        if (_selectedEngine is null || _selectedView is null) return;
        var list  = _selectedEngine.Views;
        var index = list.IndexOf(_selectedView);
        var newIndex = index + delta;
        if (newIndex < 0 || newIndex >= list.Count) return;
        list.RemoveAt(index);
        list.Insert(newIndex, _selectedView);
        RefreshViewList(keepSelection: true);
        RaiseStructureChanged();
    }

    // ── 算法链 ───────────────────────────────────────────────

    private void RefreshAlgoChain(bool keepSelection)
    {
        var prevId = _selectedAlgo?.Id;

        AlgoChainList.ItemsSource = null;
        AlgoChainList.ItemsSource = _selectedView?.AlgorithmChain;

        if (keepSelection && prevId is not null && _selectedView is not null)
        {
            var algo = _selectedView.AlgorithmChain.FirstOrDefault(a => a.Id == prevId);
            AlgoChainList.SelectedItem = algo;
        }
        else
        {
            AlgoChainList.SelectedIndex = -1;
        }
    }

    private void OnAlgoSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedAlgo = AlgoChainList.SelectedItem as AlgorithmEntry;

        if (_selectedAlgo is null)
        {
            AlgoEditBorder.Visibility = Visibility.Collapsed;
            return;
        }

        AlgoEditBorder.Visibility = Visibility.Visible;
        LoadAlgoDetail(_selectedAlgo);
    }

    private void LoadAlgoDetail(AlgorithmEntry algo)
    {
        _loading = true;

        AlgoNameBox.Text = algo.Name;

        AlgoIdBox.Items.Clear();
        foreach (var id in _algoIds)
            AlgoIdBox.Items.Add(new ComboBoxItem { Content = id, Tag = id });
        SelectComboById(AlgoIdBox, algo.AlgorithmId);

        // 将 Params 格式化为 key=value 每行一条
        AlgoParamsBox.Text = string.Join("\n",
            algo.Params.Select(kv => $"{kv.Key}={kv.Value}"));

        _loading = false;
    }

    private void OnAlgoEnabledChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        RaiseChanged();
    }

    private void OnAlgoNameChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _selectedAlgo is null) return;
        _selectedAlgo.Name = AlgoNameBox.Text;
        _loading = true;
        AlgoChainList.Items.Refresh();
        _loading = false;
        RaiseChanged();
    }

    private void OnAlgoIdChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _selectedAlgo is null) return;
        _selectedAlgo.AlgorithmId = SelectedTagString(AlgoIdBox) ?? string.Empty;
        _loading = true;
        AlgoChainList.Items.Refresh();
        _loading = false;
        RaiseChanged();
    }

    private void OnAlgoParamsChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _selectedAlgo is null) return;

        // 解析 key=value 行
        _selectedAlgo.Params.Clear();
        foreach (var line in AlgoParamsBox.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var sep = line.IndexOf('=');
            if (sep <= 0) continue;
            var key = line[..sep].Trim();
            var val = line[(sep + 1)..].Trim();
            if (!string.IsNullOrEmpty(key))
                _selectedAlgo.Params[key] = val;
        }
        RaiseChanged();
    }

    private void OnAddAlgorithm(object sender, RoutedEventArgs e)
    {
        if (_selectedView is null) return;
        var algo = new AlgorithmEntry
        {
            Name        = $"算法{_selectedView.AlgorithmChain.Count + 1}",
            AlgorithmId = _algoIds.FirstOrDefault() ?? string.Empty,
            Enabled     = true
        };
        _selectedView.AlgorithmChain.Add(algo);
        RefreshAlgoChain(keepSelection: false);
        AlgoChainList.SelectedItem = algo;
        RaiseStructureChanged();
    }

    private void OnRemoveAlgorithm(object sender, RoutedEventArgs e)
    {
        if (_selectedView is null || _selectedAlgo is null) return;
        _selectedView.AlgorithmChain.Remove(_selectedAlgo);
        _selectedAlgo = null;
        RefreshAlgoChain(keepSelection: false);
        AlgoEditBorder.Visibility = Visibility.Collapsed;
        RaiseStructureChanged();
    }

    private void OnMoveAlgoUp(object sender, RoutedEventArgs e)   => MoveAlgo(-1);
    private void OnMoveAlgoDown(object sender, RoutedEventArgs e) => MoveAlgo(+1);

    private void MoveAlgo(int delta)
    {
        if (_selectedView is null || _selectedAlgo is null) return;
        var list  = _selectedView.AlgorithmChain;
        var index = list.IndexOf(_selectedAlgo);
        var newIndex = index + delta;
        if (newIndex < 0 || newIndex >= list.Count) return;
        list.RemoveAt(index);
        list.Insert(newIndex, _selectedAlgo);
        RefreshAlgoChain(keepSelection: true);
        RaiseStructureChanged();
    }

    // ── 事件触发 ─────────────────────────────────────────────

    private void RaiseChanged()          => Changed?.Invoke(this, EventArgs.Empty);
    private void RaiseStructureChanged() => StructureChanged?.Invoke(this, EventArgs.Empty);

    // ── 辅助方法 ─────────────────────────────────────────────

    private static string BuildInheritLabel(EngineConfig? engine, IReadOnlyList<CameraDeviceInfo> cameras)
    {
        if (engine is null || string.IsNullOrEmpty(engine.CameraId))
            return "继承引擎设置（未绑定）";
        var cam = cameras.FirstOrDefault(c => c.Id == engine.CameraId);
        return $"继承引擎设置（{cam?.Name ?? engine.CameraId}）";
    }

    /// <summary>按 Tag（相机 ID 字符串）选中下拉项</summary>
    private static void SelectComboById(ComboBox box, string? id)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if ((string?)item.Tag == id)
            {
                box.SelectedItem = item;
                return;
            }
        }
        if (box.Items.Count > 0) box.SelectedIndex = 0;
    }

    /// <summary>按 Tag 字符串选中下拉项</summary>
    private static void SelectComboByTag(ComboBox box, string tag)
    {
        foreach (ComboBoxItem item in box.Items)
            if ((string?)item.Tag == tag) { box.SelectedItem = item; return; }
        if (box.Items.Count > 0) box.SelectedIndex = 0;
    }

    /// <summary>按 Content 字符串选中下拉项</summary>
    private static void SelectComboByContent(ComboBox box, string content)
    {
        foreach (ComboBoxItem item in box.Items)
            if (item.Content as string == content) { box.SelectedItem = item; return; }
        if (box.Items.Count > 0) box.SelectedIndex = 0;
    }

    /// <summary>返回当前下拉框选中项的 Tag（字符串或 null）</summary>
    private static string? SelectedTagString(ComboBox box)
        => (box.SelectedItem as ComboBoxItem)?.Tag as string;
}
