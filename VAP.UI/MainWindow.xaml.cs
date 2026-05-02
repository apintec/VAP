using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using VAP.Algorithm;
using VAP.Core.Camera;
using VAP.Core.Config;
using VAP.Core.Imaging;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Core.Solution;
using VAP.Core.Solution.Models;
using VAP.PluginHost;
using VAP.UI.Dialogs;
using VAP.UI.Panels;
using VAP.VisionEngine;

namespace VAP.UI
{
    public partial class MainWindow : Window
    {
        private RunState _runState   = RunState.Stopped;

        // 相机枚举列表（与 CameraSelector 下拉框保持同步）
        private List<CameraDeviceInfo> _cameraInfos = new();
        // FPS 统计
        private long     _lastFpsFrameIndex = -1;
        private DateTime _lastFpsTime       = DateTime.Now;
        // 检测结果统计
        private int _okCount;
        private int _ngCount;
        // 不良分类统计：defectClass → count
        private readonly Dictionary<string, int> _defectStats = new();

        private readonly IMessageBus              _bus;
        private readonly SolutionManager          _solution;
        private readonly RecentProjectsManager    _recent;
        private readonly AppSettingsManager       _appSettings;
        private readonly CameraManager            _camera;
        private readonly EngineRuntimeManager     _engineMgr;
        private readonly AlgorithmFactory         _algoFactory;

        private readonly EngineConfigPanel _enginePanel = new();
        private readonly ViewConfigPanel   _viewPanel   = new();

        public MainWindow(IMessageBus bus, SolutionManager solution,
                          RecentProjectsManager recent, AppSettingsManager appSettings,
                          CameraManager camera, EngineRuntimeManager engineMgr,
                          AlgorithmFactory algoFactory)
        {
            InitializeComponent();

            _bus         = bus;
            _solution    = solution;
            _recent      = recent;
            _appSettings = appSettings;
            _camera      = camera;
            _engineMgr   = engineMgr;
            _algoFactory = algoFactory;

            _enginePanel.Changed += (_, _) => _solution.MarkDirty();
            _viewPanel.Changed   += (_, _) => _solution.MarkDirty();

            // 引擎配置面板
            EngineSetupPanel.Changed         += (_, _) => _solution.MarkDirty();
            EngineSetupPanel.StructureChanged += OnEngineSetupStructureChanged;

            // 调试 / 单次事件
            _engineMgr.DebugQueueChanged  += OnDebugQueueChanged;
            _engineMgr.SingleRunCompleted += OnSingleRunCompleted;
            _engineMgr.ViewInspected      += OnViewInspectedDebug;
            SolutionTree.SelectedItemChanged += OnTreeSelectionChanged;

            // 加载应用设置（窗口位置、面板布局等）
            _appSettings.Load();

            // 消息总线订阅
            _bus.Subscribe<LogMessage>(OnLogMessage);
            _bus.Subscribe<RunStateMessage>(OnRunStateMessage);
            _bus.Subscribe<ImageDataMessage>(OnImageData);
            _bus.Subscribe<InspectionResultMessage>(OnInspectionResult);

            // 解决方案事件订阅
            _solution.SolutionChanged  += OnSolutionChanged;
            _solution.SolutionModified += OnSolutionModified;

            // 相机状态变化
            _camera.StateChanged += (_, _) => Dispatcher.InvokeAsync(UpdateCameraStatus);

            // 最近项目变更
            _recent.Changed += (_, _) => RefreshRecentMenu();
            _recent.PruneNonExistent();
            RefreshRecentMenu();

            // 窗口加载完成后应用布局 + 枚举相机
            Loaded += OnWindowLoaded;

            _bus.Publish(new LogMessage { Source = "UI", Content = "系统启动" });
        }

        // ─────────────────────────── 设置：加载 / 保存 ──────────────────────

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            ApplySettings(_appSettings.Current);
            EnumerateCameras();
        }

        /// <summary>将持久化设置应用到 UI（窗口位置、列宽、面板可见性）</summary>
        private void ApplySettings(AppSettings s)
        {
            // 窗口尺寸与位置
            var wp = s.Window;
            if (wp.Width > 0 && wp.Height > 0)
            {
                Width  = wp.Width;
                Height = wp.Height;
                // 确保窗口在屏幕范围内
                var screenW = SystemParameters.VirtualScreenWidth;
                var screenH = SystemParameters.VirtualScreenHeight;
                Left = wp.Left >= 0 && wp.Left + wp.Width <= screenW
                    ? wp.Left
                    : (SystemParameters.PrimaryScreenWidth  - wp.Width)  / 2;
                Top  = wp.Top  >= 0 && wp.Top  + wp.Height <= screenH
                    ? wp.Top
                    : (SystemParameters.PrimaryScreenHeight - wp.Height) / 2;
            }
            else
            {
                // 首次启动：占屏幕 90%，居中
                Width  = SystemParameters.PrimaryScreenWidth  * 0.9;
                Height = SystemParameters.PrimaryScreenHeight * 0.9;
                Left   = (SystemParameters.PrimaryScreenWidth  - Width)  / 2;
                Top    = (SystemParameters.PrimaryScreenHeight - Height) / 2;
            }

            // 列宽
            var layout = s.Layout;
            LeftColumn.Width  = new System.Windows.GridLength(
                Math.Max(layout.LeftColumnWidth,  LeftColumn.MinWidth));
            RightColumn.Width = new System.Windows.GridLength(
                Math.Max(layout.RightColumnWidth, RightColumn.MinWidth));

            // 面板可见性（菜单复选项同步）
            MenuViewSolution.IsChecked  = layout.ShowSolutionPanel;
            MenuViewDevice.IsChecked    = layout.ShowDevicePanel;
            MenuViewAlgorithm.IsChecked = layout.ShowAlgorithmPanel;
            MenuViewControl.IsChecked   = layout.ShowControlPanel;
        }

        /// <summary>将当前 UI 状态写回设置对象并持久化</summary>
        private void SaveSettings()
        {
            var s = _appSettings.Current;

            s.Window.Left   = Left;
            s.Window.Top    = Top;
            s.Window.Width  = Width;
            s.Window.Height = Height;

            s.Layout.LeftColumnWidth   = LeftColumn.Width.Value;
            s.Layout.RightColumnWidth  = RightColumn.Width.Value;
            s.Layout.ShowSolutionPanel  = MenuViewSolution.IsChecked;
            s.Layout.ShowDevicePanel    = MenuViewDevice.IsChecked;
            s.Layout.ShowAlgorithmPanel = MenuViewAlgorithm.IsChecked;
            s.Layout.ShowControlPanel   = MenuViewControl.IsChecked;

            _appSettings.Save();
        }

        // ─────────────────────────── 文件：新建 ─────────────────────────────

        private async void OnNewSolution(object sender, ExecutedRoutedEventArgs e)
        {
            if (!ConfirmCloseDirty()) return;

            var dlg = new NewSolutionDialog { Owner = this };
            if (dlg.ShowDialog() != true) return;

            var solution = _solution.New(dlg.ProjectName);
            try
            {
                await _solution.SaveAsAsync(dlg.FilePath);
                _recent.Add(dlg.FilePath, dlg.ProjectName);
                AddLog($"新建解决方案: {dlg.FilePath}");
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 保存失败: {ex.Message}", LogLevel.Error);
            }
        }

        // ─────────────────────────── 文件：打开 ─────────────────────────────

        private async void OnOpenSolution(object sender, ExecutedRoutedEventArgs e)
        {
            if (!ConfirmCloseDirty()) return;

            var dlg = new OpenFileDialog
            {
                Title  = "打开解决方案",
                Filter = SolutionManager.FileFilter
            };
            if (dlg.ShowDialog() != true) return;

            await OpenFileAsync(dlg.FileName);
        }

        private async Task OpenFileAsync(string path)
        {
            try
            {
                var solution = await _solution.OpenAsync(path);
                _recent.Add(path, solution.Name);
                AddLog($"已打开: {path}");
            }
            catch (SolutionException ex)
            {
                MessageBox.Show(this, ex.Message, "打开失败", MessageBoxButton.OK, MessageBoxImage.Error);
                _recent.Remove(path);   // 文件损坏时从最近列表移除
                AddLog($"[错误] {ex.Message}", LogLevel.Error);
            }
        }

        // ─────────────────────────── 文件：保存 ─────────────────────────────

        private void CanSave(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _solution.Current != null && _solution.IsDirty;

        private void CanSaveAs(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _solution.Current != null;

        private async void OnSaveSolution(object sender, ExecutedRoutedEventArgs e)
        {
            if (_solution.Current == null) return;

            if (_solution.Current.FilePath == null)
            {
                // 从未保存过，转为另存为
                OnSaveAs(sender, e);
                return;
            }
            try
            {
                await _solution.SaveAsync();
                AddLog("已保存");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                AddLog($"[错误] 保存失败: {ex.Message}", LogLevel.Error);
            }
        }

        private async void OnSaveAs(object sender, ExecutedRoutedEventArgs e)
        {
            if (_solution.Current == null) return;

            var dlg = new SaveFileDialog
            {
                Title      = "另存为",
                Filter     = SolutionManager.FileFilter,
                FileName   = _solution.Current.Name,
                DefaultExt = SolutionManager.FileExtension
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                await _solution.SaveAsAsync(dlg.FileName);
                _recent.Add(dlg.FileName, _solution.Current.Name);
                AddLog($"已另存为: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "另存为失败", MessageBoxButton.OK, MessageBoxImage.Error);
                AddLog($"[错误] 另存为失败: {ex.Message}", LogLevel.Error);
            }
        }

        // ─────────────────────────── 解决方案事件 ────────────────────────────

        private void OnSolutionChanged(object? sender, SolutionFile? solution)
        {
            Dispatcher.InvokeAsync(() =>
            {
                UpdateTitle();
                RefreshSolutionTree(solution);
                RefreshEngineSetupPanel(solution);
            });
        }

        /// <summary>重新加载引擎配置面板</summary>
        private void RefreshEngineSetupPanel(SolutionFile? solution)
        {
            if (solution is null) return;
            EngineSetupPanel.Load(
                solution.Engines,
                _cameraInfos,
                _algoFactory.AvailableAlgorithms);
        }

        /// <summary>引擎配置面板结构变更（增删引擎/画面/算法）</summary>
        private void OnEngineSetupStructureChanged(object? sender, EventArgs e)
        {
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            _engineMgr.RebuildRuntimes();
        }

        private void OnSolutionModified(object? sender, EventArgs e)
            => Dispatcher.InvokeAsync(UpdateTitle);

        private void UpdateTitle()
        {
            if (_solution.Current == null)
            {
                Title = "VAP - 视觉算法平台";
                return;
            }
            var dirty = _solution.IsDirty ? "●" : "";
            var file  = _solution.Current.FilePath is not null
                ? $" — {System.IO.Path.GetFileName(_solution.Current.FilePath)}"
                : " — 未保存";
            Title = $"{dirty}{_solution.Current.Name}{file}  VAP";
        }

        // ─────────────────────────── 解决方案树 ──────────────────────────────

        private void RefreshSolutionTree(SolutionFile? solution)
        {
            SolutionTree.Items.Clear();
            if (solution == null) return;
            SolutionTree.Items.Add(BuildSolutionNode(solution));
        }

        private TreeViewItem BuildSolutionNode(SolutionFile sol)
        {
            var node = MakeNode($"📁 {sol.Name}", TreeNodeKind.Solution, sol.Name);
            node.IsExpanded = true;
            node.MouseDoubleClick += (s, e) =>
            {
                if (!IsDirectClick(s, e)) return;
                RightTabControl.SelectedIndex = 0;
                e.Handled = true;
            };
            var cm = new ContextMenu();
            AddCmItem(cm, "新建引擎",  _ => CmdAddEngine());
            cm.Items.Add(new Separator());
            AddCmItem(cm, "重命名",    _ => CmdRenameSolution());
            node.ContextMenu = cm;

            foreach (var engine in sol.Engines)
                node.Items.Add(BuildEngineNode(engine, sol));

            // 通讯节点
            var commRoot = MakeNode("📡 通讯", TreeNodeKind.Communication, "comm");
            commRoot.MouseDoubleClick += (s, e) => { if (IsDirectClick(s, e)) e.Handled = true; };
            foreach (var c in sol.Communications)
                commRoot.Items.Add(MakeNode($"  {c.Name}  ({c.Type})",
                    TreeNodeKind.Communication, c.Id));
            node.Items.Add(commRoot);

            // 算法工厂
            var factory = MakeNode("🏭 算法工厂", TreeNodeKind.AlgoFactory, "factory");
            factory.MouseDoubleClick += (s, e) =>
            {
                if (!IsDirectClick(s, e)) return;
                RightTabControl.SelectedIndex = 2;
                e.Handled = true;
            };
            node.Items.Add(factory);

            return node;
        }

        private TreeViewItem BuildEngineNode(EngineConfig engine, SolutionFile sol)
        {
            var node = MakeNode($"⚙ {engine.Name}", TreeNodeKind.Engine, engine.Id);
            node.IsExpanded = true;
            node.MouseDoubleClick += (s, e) =>
            {
                if (!IsDirectClick(s, e)) return;
                RightTabControl.SelectedIndex = 4;   // 属性 Tab
                e.Handled = true;
            };

            var cm = new ContextMenu();
            AddCmItem(cm, "新建画面",  _ => CmdAddView(engine.Id));
            cm.Items.Add(new Separator());
            AddCmItem(cm, "重命名",    _ => CmdRenameEngine(engine.Id));
            AddCmItem(cm, "删除引擎",  _ => CmdDeleteEngine(engine.Id), isDestructive: true);
            node.ContextMenu = cm;

            // 相机子节点
            var cam = sol.Cameras.FirstOrDefault(c => c.Id == engine.CameraId);
            if (cam != null)
            {
                var camNode = MakeNode($"📷 {cam.Name}", TreeNodeKind.Camera, cam.Id, engine.Id);
                camNode.MouseDoubleClick += (s, e) =>
                {
                    if (!IsDirectClick(s, e)) return;
                    RightTabControl.SelectedIndex = 1;
                    e.Handled = true;
                };
                node.Items.Add(camNode);
            }

            // 画面子节点
            foreach (var view in engine.Views)
                node.Items.Add(BuildViewNode(view, engine.Id));

            return node;
        }

        private TreeViewItem BuildViewNode(ViewConfig view, string engineId)
        {
            var node = MakeNode($"🖼 {view.Name}", TreeNodeKind.View, view.Id, engineId);
            node.IsExpanded = true;
            node.MouseDoubleClick += (s, e) =>
            {
                if (!IsDirectClick(s, e)) return;
                RightTabControl.SelectedIndex = 4;   // 属性 Tab
                e.Handled = true;
            };

            var cm = new ContextMenu();
            AddCmItem(cm, "新建算法",  _ => CmdAddAlgorithm(engineId, view.Id));
            cm.Items.Add(new Separator());
            AddCmItem(cm, "重命名",    _ => CmdRenameView(engineId, view.Id));
            AddCmItem(cm, "删除画面",  _ => CmdDeleteView(engineId, view.Id), isDestructive: true);
            node.ContextMenu = cm;

            foreach (var algo in view.AlgorithmChain)
                node.Items.Add(BuildAlgoNode(algo, engineId, view.Id));

            return node;
        }

        private TreeViewItem BuildAlgoNode(AlgorithmEntry algo, string engineId, string viewId)
        {
            var node = MakeNode($"🔬 {algo.Name}", TreeNodeKind.Algorithm, algo.Id, engineId, viewId);
            node.MouseDoubleClick += (s, e) =>
            {
                if (!IsDirectClick(s, e)) return;
                RightTabControl.SelectedIndex = 2;
                e.Handled = true;
            };

            var cm = new ContextMenu();
            AddCmItem(cm, "上移",     _ => CmdMoveAlgorithm(engineId, viewId, algo.Id, up: true));
            AddCmItem(cm, "下移",     _ => CmdMoveAlgorithm(engineId, viewId, algo.Id, up: false));
            cm.Items.Add(new Separator());
            AddCmItem(cm, "重命名",   _ => CmdRenameAlgorithm(engineId, viewId, algo.Id));
            AddCmItem(cm, "删除算法", _ => CmdDeleteAlgorithm(engineId, viewId, algo.Id), isDestructive: true);
            node.ContextMenu = cm;

            return node;
        }

        // ─── 树节点工厂 & 辅助 ───

        private static TreeViewItem MakeNode(string header, TreeNodeKind kind,
            string id, string? parentId = null, string? grandParentId = null)
        {
            return new TreeViewItem
            {
                Header = header,
                Tag    = new TreeNodeTag
                {
                    Kind          = kind,
                    Id            = id,
                    ParentId      = parentId,
                    GrandParentId = grandParentId
                }
            };
        }

        /// <summary>双击事件仅响应当前节点（阻止冒泡误触父节点）</summary>
        private static bool IsDirectClick(object sender, MouseButtonEventArgs e)
            => e.OriginalSource is FrameworkElement fe && IsDescendantOf(fe, (TreeViewItem)sender);

        private static bool IsDescendantOf(DependencyObject child, DependencyObject parent)
        {
            var cur = child;
            while (cur != null)
            {
                if (cur == parent) return true;
                cur = System.Windows.Media.VisualTreeHelper.GetParent(cur);
            }
            return false;
        }

        private static void AddCmItem(ContextMenu menu, string header,
            Action<object> handler, bool isDestructive = false)
        {
            var item = new MenuItem { Header = header };
            if (isDestructive) item.Foreground = System.Windows.Media.Brushes.Tomato;
            item.Click += (s, _) => handler(s);
            menu.Items.Add(item);
        }

        // ─────────────────────────── 树选中 → 属性面板 ───────────────────────

        private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (SolutionTree.SelectedItem is not TreeViewItem selected) return;
            if (selected.Tag is not TreeNodeTag tag) return;
            LoadPropertiesPanel(tag);
        }

        private void LoadPropertiesPanel(TreeNodeTag tag)
        {
            switch (tag.Kind)
            {
                case TreeNodeKind.Engine:
                {
                    var engine = FindEngine(tag.Id);
                    if (engine is null) return;
                    _enginePanel.Load(engine, _camera.Enumerate());
                    PropertiesContent.Content = _enginePanel;
                    break;
                }
                case TreeNodeKind.View:
                {
                    var (engine, view) = FindView(tag.ParentId!, tag.Id);
                    if (engine is null || view is null) return;
                    _viewPanel.Load(view, engine, _camera.Enumerate());
                    PropertiesContent.Content = _viewPanel;
                    break;
                }
                default:
                    // 其他节点不切换内容
                    break;
            }
        }

        // ─────────────────────────── 树键盘交互 ──────────────────────────────

        private void OnTreeKeyDown(object sender, KeyEventArgs e)
        {
            if (SolutionTree.SelectedItem is not TreeViewItem selected) return;
            var tag = selected.Tag as TreeNodeTag;
            if (tag == null) return;

            if (e.Key == Key.F2)
            {
                CmdRenameNode(tag);
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                CmdDeleteNode(tag);
                e.Handled = true;
            }
        }

        private void CmdRenameNode(TreeNodeTag tag)
        {
            switch (tag.Kind)
            {
                case TreeNodeKind.Solution:    CmdRenameSolution();                                break;
                case TreeNodeKind.Engine:      CmdRenameEngine(tag.Id);                           break;
                case TreeNodeKind.View:        CmdRenameView(tag.ParentId!, tag.Id);              break;
                case TreeNodeKind.Algorithm:   CmdRenameAlgorithm(tag.ParentId!, tag.GrandParentId!, tag.Id); break;
            }
        }

        private void CmdDeleteNode(TreeNodeTag tag)
        {
            switch (tag.Kind)
            {
                case TreeNodeKind.Engine:    CmdDeleteEngine(tag.Id);                                     break;
                case TreeNodeKind.View:      CmdDeleteView(tag.ParentId!, tag.Id);                        break;
                case TreeNodeKind.Algorithm: CmdDeleteAlgorithm(tag.ParentId!, tag.GrandParentId!, tag.Id); break;
            }
        }

        // ─────────────────────────── CRUD：解决方案 ──────────────────────────

        private void CmdRenameSolution()
        {
            if (_solution.Current is null) return;
            var name = ShowInput("请输入解决方案名称:", "重命名", _solution.Current.Name);
            if (name is null || name == _solution.Current.Name) return;
            _solution.Current.Name = name;
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            UpdateTitle();
        }

        // ─────────────────────────── CRUD：引擎 ──────────────────────────────

        private void CmdAddEngine()
        {
            if (_solution.Current is null) return;
            var name = ShowInput("请输入引擎名称:", "新建引擎",
                $"引擎{_solution.Current.Engines.Count + 1}");
            if (name is null) return;

            var engine = new EngineConfig { Name = name };
            _solution.Current.Engines.Add(engine);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            AddLog($"新建引擎: {name}");
        }

        private void CmdRenameEngine(string engineId)
        {
            var engine = FindEngine(engineId);
            if (engine is null) return;
            var name = ShowInput("请输入引擎名称:", "重命名", engine.Name);
            if (name is null || name == engine.Name) return;
            engine.Name = name;
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
        }

        private void CmdDeleteEngine(string engineId)
        {
            var engine = FindEngine(engineId);
            if (engine is null) return;
            if (MessageBox.Show(this, $"确定删除引擎「{engine.Name}」？",
                    "删除引擎", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                != MessageBoxResult.Yes) return;

            _solution.Current!.Engines.Remove(engine);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            AddLog($"已删除引擎: {engine.Name}");
        }

        // ─────────────────────────── CRUD：画面 ──────────────────────────────

        private void CmdAddView(string engineId)
        {
            var engine = FindEngine(engineId);
            if (engine is null) return;
            var name = ShowInput("请输入画面名称:", "新建画面",
                $"画面{engine.Views.Count + 1}");
            if (name is null) return;

            var view = new ViewConfig { Name = name };
            engine.Views.Add(view);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            AddLog($"新建画面: {name}");
        }

        private void CmdRenameView(string engineId, string viewId)
        {
            var (_, view) = FindView(engineId, viewId);
            if (view is null) return;
            var name = ShowInput("请输入画面名称:", "重命名", view.Name);
            if (name is null || name == view.Name) return;
            view.Name = name;
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
        }

        private void CmdDeleteView(string engineId, string viewId)
        {
            var (engine, view) = FindView(engineId, viewId);
            if (engine is null || view is null) return;
            if (MessageBox.Show(this, $"确定删除画面「{view.Name}」？",
                    "删除画面", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                != MessageBoxResult.Yes) return;

            engine.Views.Remove(view);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            AddLog($"已删除画面: {view.Name}");
        }

        // ─────────────────────────── CRUD：算法 ──────────────────────────────

        private void CmdAddAlgorithm(string engineId, string viewId)
        {
            var (_, view) = FindView(engineId, viewId);
            if (view is null) return;

            var algorithmId = PromptAlgorithmId("新建算法");
            if (algorithmId is null) return;

            var runtimeAlgorithm = _algoFactory.Create(algorithmId);
            var algo = new AlgorithmEntry
            {
                AlgorithmId = algorithmId,
                Name        = runtimeAlgorithm?.Name ?? algorithmId
            };
            view.AlgorithmChain.Add(algo);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            RightTabControl.SelectedIndex = 2;
            RefreshAlgorithmFactoryList();
            AddLog($"新建算法: {algo.Name} ({algorithmId})");
        }

        private void CmdRenameAlgorithm(string engineId, string viewId, string algoId)
        {
            var (_, _, algo) = FindAlgorithm(engineId, viewId, algoId);
            if (algo is null) return;
            var name = ShowInput("请输入算法名称:", "重命名", algo.Name);
            if (name is null || name == algo.Name) return;
            algo.Name = name;
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
        }

        private void CmdDeleteAlgorithm(string engineId, string viewId, string algoId)
        {
            var (_, view, algo) = FindAlgorithm(engineId, viewId, algoId);
            if (view is null || algo is null) return;
            if (MessageBox.Show(this, $"确定删除算法「{algo.Name}」？",
                    "删除算法", MessageBoxButton.YesNo, MessageBoxImage.Warning)
                != MessageBoxResult.Yes) return;

            view.AlgorithmChain.Remove(algo);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            AddLog($"已删除算法: {algo.Name}");
        }

        private void CmdMoveAlgorithm(string engineId, string viewId, string algoId, bool up)
        {
            var (_, view, algo) = FindAlgorithm(engineId, viewId, algoId);
            if (view is null || algo is null) return;

            var list  = view.AlgorithmChain;
            var index = list.IndexOf(algo);
            var newIndex = up ? index - 1 : index + 1;
            if (newIndex < 0 || newIndex >= list.Count) return;

            list.RemoveAt(index);
            list.Insert(newIndex, algo);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
        }

        // ─────────────────────────── 查找辅助 ────────────────────────────────

        private EngineConfig? FindEngine(string engineId)
            => _solution.Current?.Engines.FirstOrDefault(e => e.Id == engineId);

        private (EngineConfig? engine, ViewConfig? view) FindView(string engineId, string viewId)
        {
            var engine = FindEngine(engineId);
            return (engine, engine?.Views.FirstOrDefault(v => v.Id == viewId));
        }

        private (EngineConfig? engine, ViewConfig? view, AlgorithmEntry? algo)
            FindAlgorithm(string engineId, string viewId, string algoId)
        {
            var (engine, view) = FindView(engineId, viewId);
            return (engine, view, view?.AlgorithmChain.FirstOrDefault(a => a.Id == algoId));
        }

        // ─────────────────────────── 输入对话框 ──────────────────────────────

        private string? ShowInput(string prompt, string title, string defaultValue = "")
        {
            var dlg = new InputDialog(prompt, title, defaultValue) { Owner = this };
            return dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.Value)
                ? dlg.Value
                : null;
        }

        private string? PromptAlgorithmId(string title)
        {
            var algorithms = _algoFactory.AvailableAlgorithms.OrderBy(x => x).ToList();
            if (algorithms.Count == 0)
            {
                MessageBox.Show(this, "当前没有已注册算法。", title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return null;
            }

            var prompt = "请输入算法 ID。\n\n可用算法:\n" + string.Join("\n", algorithms);
            var value = ShowInput(prompt, title, algorithms[0]);
            if (value is null) return null;

            value = value.Trim();
            if (_algoFactory.Create(value) != null)
                return value;

            MessageBox.Show(this, $"未找到算法: {value}", title,
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return null;
        }

        // ─────────────────────────── 最近项目 ────────────────────────────────

        private void RefreshRecentMenu()
        {
            Dispatcher.InvokeAsync(() =>
            {
                MenuRecentProjects.Items.Clear();

                if (_recent.Items.Count == 0)
                {
                    MenuRecentProjects.Items.Add(new MenuItem
                        { Header = "（无记录）", IsEnabled = false });
                    return;
                }

                int index = 1;
                foreach (var entry in _recent.Items)
                {
                    var item = new MenuItem
                    {
                        Header  = $"_{index++}  {entry.Name}   {entry.Path}",
                        ToolTip = entry.Path,
                        Tag     = entry.Path
                    };
                    var capturedPath = entry.Path;
                    item.Click += async (_, _) => await OpenFileAsync(capturedPath);
                    MenuRecentProjects.Items.Add(item);
                }

                MenuRecentProjects.Items.Add(new Separator());
                var clearItem = new MenuItem { Header = "清除最近记录(_C)" };
                clearItem.Click += (_, _) => _recent.Clear();
                MenuRecentProjects.Items.Add(clearItem);
            });
        }

        // ─────────────────────────── 窗口关闭 ────────────────────────────────

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!ConfirmCloseDirty())
            {
                e.Cancel = true;
                base.OnClosing(e);
                return;
            }
            // 停止相机采集并断开（fire-and-forget，等待最多 2s）
            Task.Run(() => _camera.DisconnectAsync()).Wait(2000);
            SaveSettings();
            base.OnClosing(e);
        }

        /// <summary>若有未保存修改，提示用户；返回 false 表示用户取消操作</summary>
        private bool ConfirmCloseDirty()
        {
            if (!_solution.IsDirty) return true;
            var name = _solution.Current?.Name ?? "解决方案";
            var result = MessageBox.Show(
                this,
                $"「{name}」有未保存的更改，是否保存？",
                "未保存的更改",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Cancel) return false;
            if (result == MessageBoxResult.Yes)
            {
                if (_solution.Current?.FilePath != null)
                {
                    Task.Run(async () => await _solution.SaveAsync()).Wait();
                }
                else
                {
                    // 无文件路径时弹出另存为对话框（必须在 UI 线程）
                    var dlg = new SaveFileDialog
                    {
                        Title      = "另存为",
                        Filter     = SolutionManager.FileFilter,
                        FileName   = _solution.Current?.Name ?? "解决方案",
                        DefaultExt = SolutionManager.FileExtension
                    };
                    if (dlg.ShowDialog(this) == true)
                        Task.Run(async () => await _solution.SaveAsAsync(dlg.FileName)).Wait();
                    else
                        return false;   // 用户取消另存为 → 取消关闭
                }
            }
            return true;
        }

        // ─────────────────────────── 视图 ───────────────────────────

        private void OnResetLayout(object sender, RoutedEventArgs e)
        {
            var defaults = new PanelLayout();
            MenuViewSolution.IsChecked  = defaults.ShowSolutionPanel;
            MenuViewDevice.IsChecked    = defaults.ShowDevicePanel;
            MenuViewAlgorithm.IsChecked = defaults.ShowAlgorithmPanel;
            MenuViewControl.IsChecked   = defaults.ShowControlPanel;
            LeftColumn.Width  = new System.Windows.GridLength(defaults.LeftColumnWidth);
            RightColumn.Width = new System.Windows.GridLength(defaults.RightColumnWidth);
            SetStatus("布局已重置");
        }

        // ─────────────────────────── 运行 ───────────────────────────

        private void CanRun(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState == RunState.Stopped || _runState == RunState.Paused;

        private void CanPause(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState == RunState.Running
                           || _runState == RunState.Single
                           || _runState == RunState.Debug;

        private void CanStop(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState != RunState.Stopped;

        private void CanStep(object sender, CanExecuteRoutedEventArgs e)
            => e.CanExecute = _runState == RunState.Debug;

        // ── 自动模式 ──────────────────────────────────────────────

        private void OnAutoRun(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Running;
            _engineMgr.ResetSn();
            _engineMgr.StartAll(EngineRunMode.Auto);
            UpdateRunState(RunStateKind.Started);
            DebugPanel.SetMode("自动模式");
            AddLog("自动运行启动");
        }

        // ── 单次模式 ──────────────────────────────────────────────

        private void OnSingleRun(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Single;
            _engineMgr.RunOnce();
            UpdateRunState(RunStateKind.SingleRun);
            DebugPanel.SetMode("单次模式");
            AddLog("单次执行启动");
        }

        // ── 调试模式 ──────────────────────────────────────────────

        private void OnDebugMode(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Debug;
            _engineMgr.StartAll(EngineRunMode.Debug);
            UpdateRunState(RunStateKind.DebugMode);
            DebugPanel.Reset();
            DebugPanel.SetMode("调试模式");
            // 切换到调试 Tab
            RightTabControl.SelectedIndex = 6;
            AddLog("进入调试模式 — 按 F10 单步执行");
        }

        private void OnStepForward(object sender, ExecutedRoutedEventArgs e)
        {
            if (!_engineMgr.StepForward())
                AddLog("调试队列为空，请等待相机采集图像");
        }

        // ── 暂停 / 停止 ───────────────────────────────────────────

        private void OnPause(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Paused;
            _engineMgr.StopAll();
            UpdateRunState(RunStateKind.Paused);
            AddLog("已暂停");
        }

        private async void OnStop(object sender, ExecutedRoutedEventArgs e)
        {
            _runState = RunState.Stopped;
            _engineMgr.StopAll();
            UpdateRunState(RunStateKind.Stopped);
            DebugPanel.Reset();
            DebugPanel.SetMode("—");
            await _camera.StopContinuousAsync();
            AddLog("已停止");
        }

        private void OnNewEngine(object sender, ExecutedRoutedEventArgs e)
        {
            if (_solution.Current == null)
            {
                MessageBox.Show(this, "请先新建或打开解决方案。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            CmdAddEngine();
        }

        // ─────────────────────────── 插件 ───────────────────────────

        private void OnPluginManager(object sender, RoutedEventArgs e)
        {
            try
            {
                var loader = AppHost.Get<PluginLoader>();
                var plugins = loader.Plugins.Values
                    .OrderBy(p => p.Name)
                    .Select(p => $"{p.Name}  ({p.Id})  v{p.Version}")
                    .ToList();

                var message = plugins.Count == 0
                    ? "未从 Plugins 目录加载到外部插件。"
                    : "已加载插件:\n\n" + string.Join("\n", plugins);

                MessageBox.Show(this, message, "插件管理器",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                SetStatus($"已加载插件: {plugins.Count}");
                AddLog($"查看插件管理器，已加载 {plugins.Count} 个插件");
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 打开插件管理器失败: {ex.Message}", LogLevel.Error);
                MessageBox.Show(this, ex.Message, "插件管理器",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ─────────────────────────── 窗口 ───────────────────────────

        private void OnWindowCascade(object sender, RoutedEventArgs e)
            => ArrangeOwnedWindows(WindowLayoutMode.Cascade);

        private void OnWindowTileH(object sender, RoutedEventArgs e)
            => ArrangeOwnedWindows(WindowLayoutMode.TileHorizontal);

        private void OnWindowTileV(object sender, RoutedEventArgs e)
            => ArrangeOwnedWindows(WindowLayoutMode.TileVertical);

        private void ArrangeOwnedWindows(WindowLayoutMode mode)
        {
            var windows = OwnedWindows.Cast<Window>().Where(w => w.IsVisible).ToList();
            if (windows.Count == 0)
            {
                SetStatus("当前没有可排列的子窗口");
                return;
            }

            var left = Left + 24;
            var top = Top + 80;
            var width = Math.Max(240, ActualWidth - 80);
            var height = Math.Max(180, ActualHeight - 140);

            switch (mode)
            {
                case WindowLayoutMode.Cascade:
                    for (var i = 0; i < windows.Count; i++)
                    {
                        windows[i].WindowState = WindowState.Normal;
                        windows[i].Width = Math.Min(640, width);
                        windows[i].Height = Math.Min(480, height);
                        windows[i].Left = left + i * 28;
                        windows[i].Top = top + i * 28;
                    }
                    SetStatus($"已层叠 {windows.Count} 个子窗口");
                    break;

                case WindowLayoutMode.TileHorizontal:
                    var rowHeight = height / windows.Count;
                    for (var i = 0; i < windows.Count; i++)
                    {
                        windows[i].WindowState = WindowState.Normal;
                        windows[i].Left = left;
                        windows[i].Top = top + i * rowHeight;
                        windows[i].Width = width;
                        windows[i].Height = rowHeight;
                    }
                    SetStatus($"已水平平铺 {windows.Count} 个子窗口");
                    break;

                case WindowLayoutMode.TileVertical:
                    var columnWidth = width / windows.Count;
                    for (var i = 0; i < windows.Count; i++)
                    {
                        windows[i].WindowState = WindowState.Normal;
                        windows[i].Left = left + i * columnWidth;
                        windows[i].Top = top;
                        windows[i].Width = columnWidth;
                        windows[i].Height = height;
                    }
                    SetStatus($"已垂直平铺 {windows.Count} 个子窗口");
                    break;
            }
        }

        // ─────────────────────────── 帮助 ───────────────────────────

        private void OnHelp(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(this,
                "常用操作:\n\n" +
                "Ctrl+N 新建解决方案\n" +
                "Ctrl+O 打开解决方案\n" +
                "Ctrl+S 保存解决方案\n" +
                "F5 自动运行，F4 单次执行，F6 调试模式，F10 单步执行\n\n" +
                "在左侧解决方案树中右键引擎、画面或算法节点，可进行新增、重命名、删除和排序。",
                "使用说明", MessageBoxButton.OK, MessageBoxImage.Information);
            SetStatus("已打开使用说明");
        }

        private void OnAbout(object sender, ExecutedRoutedEventArgs e)
        {
            MessageBox.Show(this,
                "VAP - 视觉算法平台\n版本: 1.0.0\n\n苏州元数制导智能科技有限公司",
                "关于 VAP", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnExit(object sender, RoutedEventArgs e) => Close();

        // ─────────────────────────── 相机枚举 & 连接 ───────────────────────

        private void EnumerateCameras()
        {
            _cameraInfos = _camera.Enumerate().ToList();
            CameraSelector.Items.Clear();
            foreach (var info in _cameraInfos)
                CameraSelector.Items.Add(info.ToString());

            if (_cameraInfos.Count > 0)
                CameraSelector.SelectedIndex = 0;

            UpdateCameraStatus();
            RefreshEngineSetupPanel(_solution.Current);
        }

        private void OnCameraSelectorChanged(object sender, SelectionChangedEventArgs e)
        {
            var idx = CameraSelector.SelectedIndex;
            CamInfoText.Text = idx >= 0 && idx < _cameraInfos.Count
                ? _cameraInfos[idx].Name
                : "请先选择相机";
        }

        private async void OnCameraConnect(object sender, RoutedEventArgs e)
        {
            if (_camera.Active?.IsConnected == true)
            {
                await _camera.DisconnectAsync();
                AddLog("相机已断开");
            }
            else
            {
                var idx = CameraSelector.SelectedIndex;
                if (idx < 0 || idx >= _cameraInfos.Count)
                {
                    MessageBox.Show(this, "请先在下拉框中选择相机。", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var ok = await _camera.ConnectAsync(_cameraInfos[idx]);
                AddLog(ok ? $"已连接: {_cameraInfos[idx].Name}" : "相机连接失败");
            }
        }

        /// <summary>根据 CameraManager 当前状态刷新连接栏 UI</summary>
        private void UpdateCameraStatus()
        {
            var connected = _camera.Active?.IsConnected == true;
            var live      = _camera.IsLive;

            // 连接按钮
            BtnConnect.Content    = connected ? "断开" : "连接";
            BtnConnect.Background = connected
                ? new SolidColorBrush(Color.FromRgb(0x8B, 0x1A, 0x1A))
                : new SolidColorBrush(Color.FromRgb(0x00, 0x7A, 0xCC));

            // 状态点
            CamStatusDot.Fill = connected
                ? (live ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))   // 绿：采集中
                        : new SolidColorBrush(Color.FromRgb(0xDD, 0xAA, 0x00)))  // 黄：已连接但空闲
                : new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));           // 灰：未连接

            CamStatusText.Text = connected
                ? (live ? $"采集中  |  {_camera.Active!.Width}×{_camera.Active.Height}" : "已连接（空闲）")
                : "未连接";

            // 连拍按钮文字
            BtnLive.Content = live ? "停止" : "连拍";

            // 同步 CamInfoText
            if (_camera.Active != null)
                CamInfoText.Text = _camera.Active.Name;
        }

        // ─────────────────────────── 图像预览 ───────────────────────────

        private async void OnGrabOnce(object sender, RoutedEventArgs e)
        {
            if (_camera.Active?.IsConnected != true)
            {
                SetStatus("请先连接相机");
                return;
            }
            SetStatus("单次采集...");
            var frame = await _camera.GrabOnceAsync();
            if (frame != null)
                AddLog($"单拍  |  {frame.Width}×{frame.Height}  帧号:{frame.FrameIndex}");
        }

        private async void OnLiveToggle(object sender, RoutedEventArgs e)
        {
            if (_camera.Active?.IsConnected != true)
            {
                SetStatus("请先连接相机");
                return;
            }
            if (_camera.IsLive)
            {
                await _camera.StopContinuousAsync();
                AddLog("连续采集已停止");
            }
            else
            {
                await _camera.StartContinuousAsync();
                AddLog("连续采集已启动");
            }
        }

        // ─────────────────────────── ImageData 渲染管道 ─────────────────

        /// <summary>
        /// ImageData 消息回调（运行在消息总线线程）。
        /// 相机连续采集 / 单拍 / 本地图像加载都通过此统一入口渲染。
        /// </summary>
        private void OnImageData(ImageDataMessage msg)
        {
            var img = msg.Image;

            // FPS 计算（仅对来自相机的帧计算，每秒刷新一次）
            if (img.Metadata.TryGetValue("frameIndex", out var fi) && fi is long frameIdx)
            {
                var now = DateTime.Now;
                var dt  = (now - _lastFpsTime).TotalSeconds;
                if (dt >= 1.0 && _lastFpsFrameIndex >= 0)
                {
                    var fps = (frameIdx - _lastFpsFrameIndex) / dt;
                    _lastFpsTime       = now;
                    _lastFpsFrameIndex = frameIdx;
                    Dispatcher.InvokeAsync(() =>
                        SetStatus($"FPS: {fps:F0}  帧号: {frameIdx}  {img.Width}×{img.Height}"));
                }
                else if (_lastFpsFrameIndex < 0)
                {
                    _lastFpsTime       = now;
                    _lastFpsFrameIndex = frameIdx;
                }
            }

            Dispatcher.InvokeAsync(() => ImageViewer.SetImage(img),
                System.Windows.Threading.DispatcherPriority.Render);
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
                // 加载为 FormatConvertedBitmap → Mono8 字节数组 → ImageData → 统一发布
                var src  = new BitmapImage(new Uri(dlg.FileName));
                var gray = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);
                int stride = gray.PixelWidth;
                var pixels = new byte[stride * gray.PixelHeight];
                gray.CopyPixels(pixels, stride, 0);

                var imageData = VAP.Core.Imaging.ImageData.FromBytes(
                    pixels, gray.PixelWidth, gray.PixelHeight,
                    channels: 1, cameraId: "local");
                imageData.Metadata["sourceFile"] = dlg.FileName;

                _bus.Publish(new ImageDataMessage { Image = imageData });

                SetStatus($"已加载: {System.IO.Path.GetFileName(dlg.FileName)}");
                AddLog($"打开图像: {dlg.FileName}  [{gray.PixelWidth}×{gray.PixelHeight}]");
            }
            catch (Exception ex) { AddLog($"[错误] 打开图像失败: {ex.Message}", LogLevel.Error); }
        }

        private void OnFitImage(object sender, RoutedEventArgs e)
            => ImageViewer.FitToWindow();

        private void OnActualSize(object sender, RoutedEventArgs e)
            => ImageViewer.ZoomToActual();

        // ─────────────────────────── 相机参数 ───────────────────────────

        private void OnExposureChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => ExposureBox.Text = ((int)e.NewValue).ToString();

        private void OnGainChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => GainBox.Text = e.NewValue.ToString("F1");

        private void OnFreqChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => FreqBox.Text = ((int)e.NewValue).ToString();

        private void OnApplyCameraParams(object sender, RoutedEventArgs e)
        {
            // 应用到实时相机
            if (double.TryParse(ExposureBox.Text, out var exp))
                _camera.ApplyExposure(exp);
            if (double.TryParse(GainBox.Text, out var gain))
                _camera.ApplyGain(gain);

            // 写回解决方案模型，触发脏标记
            if (_solution.Current?.Cameras is { Count: > 0 } cameras)
            {
                var cam = cameras[0];
                cam.Params["exposureUs"]    = ExposureBox.Text;
                cam.Params["gainDb"]        = GainBox.Text;
                cam.Params["triggerFreqHz"] = FreqBox.Text;
                _solution.MarkDirty();
            }

            AddLog($"应用相机参数 — 曝光:{ExposureBox.Text}μs  增益:{GainBox.Text}dB  频率:{FreqBox.Text}Hz");
            SetStatus("相机参数已应用");
        }

        // ─────────────────────────── 算法 ───────────────────────────

        private void OnLoadAlgorithm(object sender, RoutedEventArgs e)
        {
            RefreshAlgorithmFactoryList();

            if (!TryGetSelectedAlgorithmTarget(out var engineId, out var viewId))
            {
                MessageBox.Show(this, "请先在左侧解决方案树中选择一个画面或画面下的算法节点。",
                    "加载算法", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var (_, view) = FindView(engineId, viewId);
            if (view is null) return;

            var algorithmId = PromptAlgorithmId("加载算法");
            if (algorithmId is null) return;

            var runtimeAlgorithm = _algoFactory.Create(algorithmId);
            var entry = new AlgorithmEntry
            {
                AlgorithmId = algorithmId,
                Name        = runtimeAlgorithm?.Name ?? algorithmId
            };

            view.AlgorithmChain.Add(entry);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
            _engineMgr.RebuildRuntimes();
            RightTabControl.SelectedIndex = 2;
            AddLog($"加载算法到画面「{view.Name}」: {entry.Name} ({algorithmId})");
        }

        private void OnRemoveAlgorithm(object sender, RoutedEventArgs e)
        {
            if (AlgorithmList.SelectedItem == null) return;
            AddLog($"移除算法: {AlgorithmList.SelectedItem}");
            AlgorithmList.Items.Remove(AlgorithmList.SelectedItem);
        }

        private void RefreshAlgorithmFactoryList()
        {
            AlgorithmList.Items.Clear();
            foreach (var id in _algoFactory.AvailableAlgorithms.OrderBy(x => x))
            {
                var algorithm = _algoFactory.Create(id);
                AlgorithmList.Items.Add($"{id} - {algorithm?.Name ?? id}");
            }
        }

        private bool TryGetSelectedAlgorithmTarget(out string engineId, out string viewId)
        {
            engineId = string.Empty;
            viewId = string.Empty;

            if (SolutionTree.SelectedItem is not TreeViewItem selected ||
                selected.Tag is not TreeNodeTag tag)
                return false;

            switch (tag.Kind)
            {
                case TreeNodeKind.View:
                    engineId = tag.ParentId ?? string.Empty;
                    viewId = tag.Id;
                    return engineId.Length > 0;

                case TreeNodeKind.Algorithm:
                    engineId = tag.ParentId ?? string.Empty;
                    viewId = tag.GrandParentId ?? string.Empty;
                    return engineId.Length > 0 && viewId.Length > 0;

                default:
                    return false;
            }
        }

        // ─────────────────────────── 日志 ───────────────────────────

        private void OnClearLog(object sender, RoutedEventArgs e) => LogList.Items.Clear();

        private void AddLog(string msg, LogLevel level = LogLevel.Info)
            => _bus.Publish(new LogMessage { Source = "UI", Content = msg, Level = level });

        // ─────────────────────────── 检测结果 ────────────────────────────────

        private void OnInspectionResult(InspectionResultMessage msg)
        {
            var r = msg.Result;
            Dispatcher.InvokeAsync(() =>
            {
                // ── 计数器 ──────────────────────────────────────────
                if (r.IsOk) _okCount++;
                else         _ngCount++;
                var total = _okCount + _ngCount;
                OkCount.Text    = _okCount.ToString();
                NgCount.Text    = _ngCount.ToString();
                TotalCount.Text = total.ToString();
                YieldRate.Text  = total > 0 ? $"{_okCount * 100.0 / total:F1}%" : "—";

                // ── 缺陷分类 ─────────────────────────────────────────
                var defectClass = r.DefectClass ?? string.Empty;
                if (!r.IsOk && !string.IsNullOrEmpty(defectClass))
                {
                    _defectStats.TryGetValue(defectClass, out var cnt);
                    _defectStats[defectClass] = cnt + 1;
                    RefreshDefectStats();
                }

                // ── 颜色 ──────────────────────────────────────────────
                var resultColor = r.IsOk
                    ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))
                    : new SolidColorBrush(Color.FromRgb(0xE0, 0x52, 0x52));

                // ── 插入结果行（最新在最前）──────────────────────────
                ResultList.Items.Insert(0, new ResultItem
                {
                    Sn          = r.Sn,
                    Time        = r.Timestamp.ToString("HH:mm:ss.fff"),
                    ViewName    = r.ViewName,
                    Result      = r.IsOk ? "OK" : "NG",
                    ResultColor = resultColor,
                    Defect      = defectClass,
                    ElapsedMs   = $"{r.ElapsedMs:F1}",
                    IsOk        = r.IsOk
                });

                // 限制列表长度（最多保留 500 条）
                while (ResultList.Items.Count > 500)
                    ResultList.Items.RemoveAt(ResultList.Items.Count - 1);

                // ── 记录器状态提示 ───────────────────────────────────
                var gs = _solution.Current?.GlobalSettings;
                RecorderStatusText.Text = gs?.SaveResultEnabled == true
                    ? "● 记录中"
                    : "○ 未记录";
                RecorderStatusText.Foreground = gs?.SaveResultEnabled == true
                    ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))
                    : new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));

                // ── 更新图像叠加层 ────────────────────────────────────
                UpdateResultOverlays(r);
            });
        }

        private void RefreshDefectStats()
        {
            var ngTotal = _ngCount;
            DefectStatsList.Items.Clear();
            foreach (var kv in _defectStats.OrderByDescending(kv => kv.Value))
            {
                DefectStatsList.Items.Add(new DefectStatItem
                {
                    DefectClass = kv.Key,
                    Count       = kv.Value,
                    Ratio       = ngTotal > 0 ? $"{kv.Value * 100.0 / ngTotal:F1}%" : "—",
                });
            }
        }

        private void OnClearResultStats(object sender, RoutedEventArgs e)
        {
            _okCount = 0;
            _ngCount = 0;
            _defectStats.Clear();
            OkCount.Text    = "0";
            NgCount.Text    = "0";
            TotalCount.Text = "0";
            YieldRate.Text  = "—";
            ResultList.Items.Clear();
            DefectStatsList.Items.Clear();
            _engineMgr.ResetSn();
        }

        private void OnExportResultCsv(object sender, RoutedEventArgs e)
        {
            if (ResultList.Items.Count == 0)
            {
                MessageBox.Show(this, "结果列表为空，无数据可导出。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title      = "导出检测结果",
                Filter     = "CSV 文件 (*.csv)|*.csv",
                FileName   = $"results_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                DefaultExt = ".csv"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                using var writer = new System.IO.StreamWriter(dlg.FileName, false, System.Text.Encoding.UTF8);
                writer.WriteLine("Sn,时间,画面,结果,缺陷分类,耗时ms");
                foreach (ResultItem item in ResultList.Items)
                    writer.WriteLine($"{item.Sn},{item.Time},{CsvEscape(item.ViewName)},{item.Result},{CsvEscape(item.Defect)},{item.ElapsedMs}");
                AddLog($"结果已导出: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "导出失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string CsvEscape(string v)
            => v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;

        private void UpdateResultOverlays(VAP.Core.Models.InspectionResult r)
        {
            if (r.IsOk) { ImageViewer.ClearOverlays(); return; }

            // NG 时在图像上叠加缺陷标注
            var overlays = new List<Controls.OverlayItem>();
            foreach (var a in r.AlgorithmResults.Where(x => !x.IsOk))
            {
                // 若算法在 Data["Rect"] 中写入了矩形坐标（x,y,w,h 均为 double），则使用它
                if (a.Data.TryGetValue("Rect", out var rectObj)
                    && rectObj is double[] rc && rc.Length >= 4)
                {
                    overlays.Add(new Controls.OverlayItem
                    {
                        Bounds = new System.Windows.Rect(rc[0], rc[1], rc[2], rc[3]),
                        Label  = a.DefectType ?? "NG",
                        IsOk   = false
                    });
                }
                // 否则显示全图 NG 标识（0 大小 Rect → ImageViewer 忽略空矩形，仅显示 Label）
                else
                {
                    overlays.Add(new Controls.OverlayItem
                    {
                        Bounds = new System.Windows.Rect(4, 4, 80, 20),
                        Label  = a.DefectType ?? "NG",
                        IsOk   = false,
                        Shape  = Controls.OverlayShape.Rectangle
                    });
                }
            }
            ImageViewer.SetOverlays(overlays);
        }

        private void OnLogMessage(LogMessage msg)
        {
            Dispatcher.InvokeAsync(() =>
            {
                var prefix = msg.Level switch
                {
                    LogLevel.Warning => "[W]",
                    LogLevel.Error   => "[E]",
                    LogLevel.Debug   => "[D]",
                    _                => "[I]"
                };
                var entry = $"[{msg.Timestamp:HH:mm:ss.fff}]{prefix}[{msg.Source}] {msg.Content}";
                LogList.Items.Add(entry);
                LogList.ScrollIntoView(entry);
            });
        }

        private void OnRunStateMessage(RunStateMessage msg)
        {
            Dispatcher.InvokeAsync(() =>
            {
                var (text, color) = msg.State switch
                {
                    RunStateKind.Started   => ("▶ 运行中",  System.Windows.Media.Brushes.Green),
                    RunStateKind.SingleRun => ("▷ 单次执行", new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0xCC, 0x88))),
                    RunStateKind.DebugMode => ("⚙ 调试中",  System.Windows.Media.Brushes.DarkOrange),
                    RunStateKind.Paused    => ("⏸ 已暂停",  System.Windows.Media.Brushes.DarkOrange),
                    _                      => ("■ 停止",    System.Windows.Media.Brushes.Red),
                };
                RunStateText.Text       = text;
                RunStateText.Foreground = color;
                SetStatus(text);
            });
        }

        // ── 调试 / 单次事件 ───────────────────────────────────────

        private void OnDebugQueueChanged(object? sender, int depth)
        {
            Dispatcher.InvokeAsync(() =>
            {
                DebugPanel.SetQueueDepth(depth);
                // 状态栏补充提示
                if (_runState == RunState.Debug)
                    SetStatus($"⚙ 调试中  队列: {depth} 帧 — 按 F10 单步");
            });
        }

        private void OnSingleRunCompleted(object? sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _runState = RunState.Stopped;
                UpdateRunState(RunStateKind.Stopped);
                AddLog("单次执行完成，已自动停止");
            });
        }

        private void OnViewInspectedDebug(object? sender, ViewInspectionResult vr)
        {
            if (_runState != RunState.Debug) return;
            Dispatcher.InvokeAsync(() => DebugPanel.ShowStepResult(vr));
        }

        // ─────────────────────────── 辅助 ───────────────────────────

        private void SetStatus(string msg) => StatusText.Text = msg;

        private void UpdateRunState(RunStateKind state, string? reason = null)
            => _bus.Publish(new RunStateMessage { State = state, Reason = reason });
    }

    internal enum RunState { Stopped, Running, Single, Debug, Paused }

    internal enum WindowLayoutMode { Cascade, TileHorizontal, TileVertical }

    /// <summary>结果列表行视图模型</summary>
    internal sealed class ResultItem
    {
        public int    Sn        { get; set; }
        public string Time      { get; set; } = string.Empty;
        public string ViewName  { get; set; } = string.Empty;
        public string Result    { get; set; } = string.Empty;
        public Brush  ResultColor { get; set; } = Brushes.White;
        public string Defect    { get; set; } = string.Empty;
        public string ElapsedMs { get; set; } = string.Empty;
        public bool   IsOk      { get; set; }
    }

    /// <summary>不良分类统计行视图模型</summary>
    internal sealed class DefectStatItem
    {
        public string DefectClass { get; set; } = string.Empty;
        public int    Count       { get; set; }
        public string Ratio       { get; set; } = string.Empty;
    }

    internal enum TreeNodeKind { Solution, Engine, Camera, View, Algorithm, Communication, AlgoFactory }

    internal sealed class TreeNodeTag
    {
        public TreeNodeKind Kind          { get; init; }
        public string       Id            { get; init; } = "";
        /// <summary>Engine Id（View / Camera / Algorithm 用）</summary>
        public string?      ParentId      { get; init; }
        /// <summary>View Id（Algorithm 用）</summary>
        public string?      GrandParentId { get; init; }
    }
}
