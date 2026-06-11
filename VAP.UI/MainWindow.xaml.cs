using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using VAP.Algorithm;
using VAP.Core.Imaging;
using VAP.Core.Interfaces;
using VAP.Core.Models;
using VAP.PluginHost;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Solution;
using VAP.Solution.Models;
using VAP.UI.Dialogs;

namespace VAP.UI
{
    public partial class MainWindow : Window
    {
        private readonly IMessageBus _bus;
        private readonly SolutionManager _solution;
        private readonly RecentProjectsManager _recent;
        private readonly AlgorithmFactory _algoFactory;

        // 当前选中的算法参数定义
        private AlgorithmInfo? _currentAlgorithmInfo;
        private readonly Dictionary<string, object> _algorithmParams = new();

        // 文件列表
        private readonly List<string> _imageFiles = new();
        private int _currentFileIndex = -1;

        // 当前图像
        private ImageData? _currentImage;

        // 批量分析取消令牌
        private CancellationTokenSource? _batchCts;

        // 检测结果统计
        private int _okCount;
        private int _ngCount;
        private int _sn;
        private readonly Dictionary<string, int> _defectStats = new();

        public MainWindow(IMessageBus bus, SolutionManager solution,
                          RecentProjectsManager recent, AlgorithmFactory algoFactory)
        {
            InitializeComponent();

            _bus = bus;
            _solution = solution;
            _recent = recent;
            _algoFactory = algoFactory;

            // 加载应用设置
            Loaded += OnWindowLoaded;

            // 消息总线订阅
            _bus.Subscribe<LogMessage>(OnLogMessage);
            _bus.Subscribe<ImageDataMessage>(OnImageData);

            // 解决方案事件订阅
            _solution.SolutionChanged += OnSolutionChanged;
            _solution.SolutionModified += OnSolutionModified;

            // 最近项目变更
            _recent.Changed += (_, _) => RefreshRecentMenu();
            _recent.PruneNonExistent();
            RefreshRecentMenu();

            // 初始化算法列表
            RefreshAlgorithmList();

            _bus.Publish(new LogMessage { Source = "UI", Content = "系统启动（离线模式）" });
        }

        // ─────────────────────────── 窗口加载 ──────────────────────

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            UpdateTitle();
            SetStatus("就绪 - 请打开图像文件或解决方案");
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
                Title = "打开解决方案",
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
                _recent.Remove(path);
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
                Title = "另存为",
                Filter = SolutionManager.FileFilter,
                FileName = _solution.Current.Name,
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
                AddLog($"[错误] {ex.Message}", LogLevel.Error);
            }
        }

        // ─────────────────────────── 解决方案事件 ────────────────────────────

        private void OnSolutionChanged(object? sender, SolutionFile? solution)
        {
            Dispatcher.InvokeAsync(() =>
            {
                UpdateTitle();
                RefreshSolutionTree(solution);
            });
        }

        private void OnSolutionModified(object? sender, EventArgs e)
            => Dispatcher.InvokeAsync(UpdateTitle);

        private void UpdateTitle()
        {
            if (_solution.Current == null)
            {
                Title = "VAP - 离线视觉算法分析平台";
                return;
            }
            var dirty = _solution.IsDirty ? "●" : "";
            var file = _solution.Current.FilePath is not null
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

            var cm = new ContextMenu();
            AddCmItem(cm, "重命名", _ => CmdRenameSolution());
            node.ContextMenu = cm;

            foreach (var engine in sol.Engines)
                node.Items.Add(BuildEngineNode(engine));

            return node;
        }

        private TreeViewItem BuildEngineNode(EngineConfig engine)
        {
            var node = MakeNode($"⚙ {engine.Name}", TreeNodeKind.Engine, engine.Id);
            node.IsExpanded = true;

            var cm = new ContextMenu();
            AddCmItem(cm, "重命名", _ => CmdRenameEngine(engine.Id));
            AddCmItem(cm, "删除引擎", _ => CmdDeleteEngine(engine.Id), isDestructive: true);
            node.ContextMenu = cm;

            foreach (var view in engine.Views)
                node.Items.Add(BuildViewNode(view, engine.Id));

            return node;
        }

        private TreeViewItem BuildViewNode(ViewConfig view, string engineId)
        {
            var node = MakeNode($"🖼 {view.Name}", TreeNodeKind.View, view.Id, engineId);
            node.IsExpanded = true;

            var cm = new ContextMenu();
            AddCmItem(cm, "新建算法", _ => CmdAddAlgorithm(engineId, view.Id));
            cm.Items.Add(new Separator());
            AddCmItem(cm, "重命名", _ => CmdRenameView(engineId, view.Id));
            AddCmItem(cm, "删除画面", _ => CmdDeleteView(engineId, view.Id), isDestructive: true);
            node.ContextMenu = cm;

            foreach (var algo in view.AlgorithmChain)
                node.Items.Add(BuildAlgoNode(algo, engineId, view.Id));

            return node;
        }

        private TreeViewItem BuildAlgoNode(AlgorithmEntry algo, string engineId, string viewId)
        {
            var node = MakeNode($"🔬 {algo.Name}", TreeNodeKind.Algorithm, algo.Id, engineId, viewId);

            var cm = new ContextMenu();
            AddCmItem(cm, "重命名", _ => CmdRenameAlgorithm(engineId, viewId, algo.Id));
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
                Tag = new TreeNodeTag
                {
                    Kind = kind,
                    Id = id,
                    ParentId = parentId,
                    GrandParentId = grandParentId
                }
            };
        }

        private static void AddCmItem(ContextMenu menu, string header,
            Action<object> handler, bool isDestructive = false)
        {
            var item = new MenuItem { Header = header };
            if (isDestructive) item.Foreground = Brushes.Tomato;
            item.Click += (s, _) => handler(s);
            menu.Items.Add(item);
        }

        // ─────────────────────────── 树选中 → 属性面板 ───────────────────────

        private void OnTreeSelectionChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            // 可扩展：选中节点时显示属性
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
                case TreeNodeKind.Solution: CmdRenameSolution(); break;
                case TreeNodeKind.Engine: CmdRenameEngine(tag.Id); break;
                case TreeNodeKind.View: CmdRenameView(tag.ParentId!, tag.Id); break;
                case TreeNodeKind.Algorithm: CmdRenameAlgorithm(tag.ParentId!, tag.GrandParentId!, tag.Id); break;
            }
        }

        private void CmdDeleteNode(TreeNodeTag tag)
        {
            switch (tag.Kind)
            {
                case TreeNodeKind.Engine: CmdDeleteEngine(tag.Id); break;
                case TreeNodeKind.View: CmdDeleteView(tag.ParentId!, tag.Id); break;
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
            if (_solution.Current == null) return;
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
                Name = runtimeAlgorithm?.Name ?? algorithmId
            };
            view.AlgorithmChain.Add(algo);
            _solution.MarkDirty();
            RefreshSolutionTree(_solution.Current);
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
                MessageBox.Show(this, "当前没有已注册算法。请先加载算法插件。", title,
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
                        Header = $"_{index++}  {entry.Name}   {entry.Path}",
                        ToolTip = entry.Path,
                        Tag = entry.Path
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
            SaveSettings();
            base.OnClosing(e);
        }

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
                    var dlg = new SaveFileDialog
                    {
                        Title = "另存为",
                        Filter = SolutionManager.FileFilter,
                        FileName = _solution.Current?.Name ?? "解决方案",
                        DefaultExt = SolutionManager.FileExtension
                    };
                    if (dlg.ShowDialog(this) == true)
                        Task.Run(async () => await _solution.SaveAsAsync(dlg.FileName)).Wait();
                    else
                        return false;
                }
            }
            return true;
        }

        private void SaveSettings()
        {
            // TODO: 保存窗口位置等设置
        }

        // ─────────────────────────── 视图 ───────────────────────────

        private void OnResetLayout(object sender, RoutedEventArgs e)
        {
            LeftColumn.Width = new System.Windows.GridLength(260);
            RightColumn.Width = new System.Windows.GridLength(310);
            SetStatus("布局已重置");
        }

        // ─────────────────────────── 图像加载 ───────────────────────────

        private void OnOpenLocalImage(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "打开图像",
                Filter = "图像文件 (*.bmp;*.jpg;*.png;*.tif)|*.bmp;*.jpg;*.jpeg;*.png;*.tif;*.tiff|所有文件|*.*",
                Multiselect = false
            };
            if (dlg.ShowDialog() != true) return;

            LoadAndDisplayImage(dlg.FileName);
        }

        private void OnOpenImageFolder(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "选择图像文件夹"
            };

            if (dialog.ShowDialog() != true) return;

            LoadImageFolder(dialog.FolderName);
        }

        private void LoadImageFolder(string folderPath)
        {
            _imageFiles.Clear();
            FileListBox.Items.Clear();

            var extensions = new[] { "*.bmp", "*.jpg", "*.jpeg", "*.png", "*.tif", "*.tiff" };
            foreach (var ext in extensions)
            {
                _imageFiles.AddRange(Directory.GetFiles(folderPath, ext, SearchOption.TopDirectoryOnly));
            }

            _imageFiles.Sort();

            foreach (var file in _imageFiles)
            {
                FileListBox.Items.Add(System.IO.Path.GetFileName(file));
            }

            AddLog($"已加载文件夹: {folderPath} ({_imageFiles.Count} 张图像)");
            SetStatus($"已加载 {_imageFiles.Count} 张图像");

            if (_imageFiles.Count > 0)
            {
                FileListBox.SelectedIndex = 0;
            }
        }

        private void OnClearFileList(object sender, RoutedEventArgs e)
        {
            _imageFiles.Clear();
            FileListBox.Items.Clear();
            _currentFileIndex = -1;
            SetStatus("文件列表已清空");
        }

        private void OnFileSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FileListBox.SelectedIndex < 0 || FileListBox.SelectedIndex >= _imageFiles.Count)
                return;

            _currentFileIndex = FileListBox.SelectedIndex;
            LoadAndDisplayImage(_imageFiles[_currentFileIndex]);
        }

        private void OnFileDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FileListBox.SelectedIndex < 0 || FileListBox.SelectedIndex >= _imageFiles.Count)
                return;

            LoadAndDisplayImage(_imageFiles[FileListBox.SelectedIndex]);
        }

        private void LoadAndDisplayImage(string filePath)
        {
            try
            {
                var src = new BitmapImage(new Uri(filePath));
                var gray = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);
                int stride = gray.PixelWidth;
                var pixels = new byte[stride * gray.PixelHeight];
                gray.CopyPixels(pixels, stride, 0);

                var imageData = ImageData.FromBytes(
                    pixels, gray.PixelWidth, gray.PixelHeight,
                    channels: 1, cameraId: "local");
                imageData.Metadata["sourceFile"] = filePath;

                _bus.Publish(new ImageDataMessage { Image = imageData });

                SetStatus($"已加载: {System.IO.Path.GetFileName(filePath)}");
                AddLog($"打开图像: {filePath}  [{gray.PixelWidth}×{gray.PixelHeight}]");
            }
            catch (Exception ex) { AddLog($"[错误] 打开图像失败: {ex.Message}", LogLevel.Error); }
        }

        private void OnFitImage(object sender, RoutedEventArgs e)
            => ImageViewer.FitToWindow();

        private void OnActualSize(object sender, RoutedEventArgs e)
            => ImageViewer.ZoomToActual();

        // ─────────────────────────── ImageData 渲染管道 ─────────────────

        private void OnImageData(ImageDataMessage msg)
        {
            var img = msg.Image;
            _currentImage = img;
            Dispatcher.InvokeAsync(() => ImageViewer.SetImage(img),
                System.Windows.Threading.DispatcherPriority.Render);
        }

        // ─────────────────────────── 算法执行 ───────────────────────────

        private void OnRunAnalysis(object sender, RoutedEventArgs e)
        {
            if (_currentImage == null || _currentImage.IsEmpty)
            {
                SetStatus("请先加载图像");
                AddLog("[警告] 无图像可分析", LogLevel.Warning);
                return;
            }

            if (AlgorithmSelector.SelectedIndex < 0)
            {
                SetStatus("请先选择算法");
                AddLog("[警告] 未选择算法", LogLevel.Warning);
                return;
            }

            var algorithmId = _algoFactory.AvailableAlgorithms
                .OrderBy(x => x)
                .ElementAtOrDefault(AlgorithmSelector.SelectedIndex);

            if (algorithmId == null) return;

            var algo = _algoFactory.Create(algorithmId);
            if (algo == null)
            {
                AddLog($"[错误] 无法创建算法实例: {algorithmId}", LogLevel.Error);
                return;
            }

            // 构建算法上下文
            var ctx = new AlgorithmContext
            {
                Image = _currentImage,
                Parameters = new Dictionary<string, object>(_algorithmParams)
            };

            // 初始化算法
            try
            {
                algo.Initialize(ctx.Parameters);
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 算法初始化失败: {ex.Message}", LogLevel.Error);
                algo.Dispose();
                return;
            }

            // 执行算法
            var sw = System.Diagnostics.Stopwatch.StartNew();
            AlgorithmResult result;
            try
            {
                result = algo.Execute(ctx);
            }
            catch (Exception ex)
            {
                result = new AlgorithmResult
                {
                    IsOk = false,
                    DefectType = $"执行异常: {ex.Message}",
                    Score = 0
                };
                AddLog($"[错误] 算法执行异常: {ex.Message}", LogLevel.Error);
            }
            sw.Stop();

            // 更新统计
            _sn++;
            if (result.IsOk) _okCount++; else _ngCount++;
            var total = _okCount + _ngCount;

            OkCount.Text = _okCount.ToString();
            NgCount.Text = _ngCount.ToString();
            TotalCount.Text = total.ToString();
            YieldRate.Text = total > 0 ? $"{_okCount * 100.0 / total:F1}%" : "—";

            // 不良分类统计
            var defectClass = result.DefectType ?? string.Empty;
            if (!result.IsOk && !string.IsNullOrEmpty(defectClass))
            {
                _defectStats.TryGetValue(defectClass, out var cnt);
                _defectStats[defectClass] = cnt + 1;
                RefreshDefectStats();
            }

            // 结果颜色
            var resultColor = result.IsOk
                ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))
                : new SolidColorBrush(Color.FromRgb(0xE0, 0x52, 0x52));

            // 获取文件名
            var fileName = _currentImage.Metadata.TryGetValue("sourceFile", out var sf)
                ? System.IO.Path.GetFileName(sf.ToString())
                : "—";

            // 插入结果行
            ResultList.Items.Insert(0, new ResultItem
            {
                Sn = _sn,
                Time = DateTime.Now.ToString("HH:mm:ss.fff"),
                FileName = fileName,
                Result = result.IsOk ? "OK" : "NG",
                ResultColor = resultColor,
                Defect = defectClass,
                ElapsedMs = $"{sw.Elapsed.TotalMilliseconds:F1}",
                IsOk = result.IsOk
            });

            // 限制列表长度
            while (ResultList.Items.Count > 500)
                ResultList.Items.RemoveAt(ResultList.Items.Count - 1);

            // 图像叠加层
            UpdateResultOverlays(result);

            // 日志
            var logMsg = result.IsOk
                ? $"分析完成: OK  [{fileName}]  {sw.Elapsed.TotalMilliseconds:F1}ms"
                : $"分析完成: NG  [{fileName}]  {defectClass}  {sw.Elapsed.TotalMilliseconds:F1}ms";
            AddLog(logMsg);
            SetStatus(result.IsOk ? "OK" : $"NG - {defectClass}");

            // 释放算法资源
            algo.Dispose();
        }

        private void RefreshDefectStats()
        {
            var ngTotal = _ngCount;
            DefectStatsList.Items.Clear();
            foreach (var kv in _defectStats.OrderByDescending(kv => kv.Value))
            {
                var ratio = ngTotal > 0 ? $"{kv.Value * 100.0 / ngTotal:F1}%" : "—";
                DefectStatsList.Items.Add(new DefectStatItem
                {
                    DefectClass = kv.Key,
                    Count = kv.Value,
                    Ratio = ratio,
                });
            }
        }

        // ─────────────────────────── 批量分析 ───────────────────────────

        private async void OnBatchAnalysis(object sender, RoutedEventArgs e)
        {
            if (_imageFiles.Count == 0)
            {
                SetStatus("请先打开图像文件夹");
                AddLog("[警告] 无图像可批量分析", LogLevel.Warning);
                return;
            }

            if (AlgorithmSelector.SelectedIndex < 0)
            {
                SetStatus("请先选择算法");
                AddLog("[警告] 未选择算法", LogLevel.Warning);
                return;
            }

            var algorithmId = _algoFactory.AvailableAlgorithms
                .OrderBy(x => x)
                .ElementAtOrDefault(AlgorithmSelector.SelectedIndex);

            if (algorithmId == null) return;

            var algo = _algoFactory.Create(algorithmId);
            if (algo == null)
            {
                AddLog($"[错误] 无法创建算法实例: {algorithmId}", LogLevel.Error);
                return;
            }

            // 初始化算法
            try
            {
                algo.Initialize(_algorithmParams);
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 算法初始化失败: {ex.Message}", LogLevel.Error);
                algo.Dispose();
                return;
            }

            _batchCts = new CancellationTokenSource();
            BtnStopBatch.IsEnabled = true;
            var token = _batchCts.Token;

            var totalImages = _imageFiles.Count;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            AddLog($"开始批量分析: {totalImages} 张图像, 算法: {algorithmId}");
            SetStatus($"批量分析中... 0/{totalImages}");

            await Task.Run(() =>
            {
                for (int i = 0; i < totalImages; i++)
                {
                    if (token.IsCancellationRequested)
                    {
                        Dispatcher.InvokeAsync(() => AddLog("批量分析已取消"));
                        break;
                    }

                    var filePath = _imageFiles[i];
                    var fileName = System.IO.Path.GetFileName(filePath);

                    try
                    {
                        // 加载图像
                        var src = new BitmapImage(new Uri(filePath));
                        var gray = new FormatConvertedBitmap(src, PixelFormats.Gray8, null, 0);
                        int stride = gray.PixelWidth;
                        var pixels = new byte[stride * gray.PixelHeight];
                        gray.CopyPixels(pixels, stride, 0);

                        var imageData = ImageData.FromBytes(
                            pixels, gray.PixelWidth, gray.PixelHeight,
                            channels: 1, cameraId: "batch");
                        imageData.Metadata["sourceFile"] = filePath;

                        // 构建上下文
                        var ctx = new AlgorithmContext
                        {
                            Image = imageData,
                            Parameters = new Dictionary<string, object>(_algorithmParams)
                        };

                        // 执行算法
                        var algoSw = System.Diagnostics.Stopwatch.StartNew();
                        AlgorithmResult result;
                        try
                        {
                            result = algo.Execute(ctx);
                        }
                        catch (Exception ex)
                        {
                            result = new AlgorithmResult
                            {
                                IsOk = false,
                                DefectType = $"执行异常: {ex.Message}",
                                Score = 0
                            };
                        }
                        algoSw.Stop();

                        // 更新统计（UI 线程）
                        var capturedResult = result;
                        var capturedFileName = fileName;
                        var capturedElapsed = algoSw.Elapsed.TotalMilliseconds;
                        var capturedIndex = i;

                        Dispatcher.InvokeAsync(() =>
                        {
                            _sn++;
                            if (capturedResult.IsOk) _okCount++; else _ngCount++;
                            var total = _okCount + _ngCount;

                            OkCount.Text = _okCount.ToString();
                            NgCount.Text = _ngCount.ToString();
                            TotalCount.Text = total.ToString();
                            YieldRate.Text = total > 0 ? $"{_okCount * 100.0 / total:F1}%" : "—";

                            var defectClass = capturedResult.DefectType ?? string.Empty;
                            if (!capturedResult.IsOk && !string.IsNullOrEmpty(defectClass))
                            {
                                _defectStats.TryGetValue(defectClass, out var cnt);
                                _defectStats[defectClass] = cnt + 1;
                            }

                            var resultColor = capturedResult.IsOk
                                ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))
                                : new SolidColorBrush(Color.FromRgb(0xE0, 0x52, 0x52));

                            ResultList.Items.Insert(0, new ResultItem
                            {
                                Sn = _sn,
                                Time = DateTime.Now.ToString("HH:mm:ss.fff"),
                                FileName = capturedFileName,
                                Result = capturedResult.IsOk ? "OK" : "NG",
                                ResultColor = resultColor,
                                Defect = defectClass,
                                ElapsedMs = $"{capturedElapsed:F1}",
                                IsOk = capturedResult.IsOk
                            });

                            // 限制列表长度
                            while (ResultList.Items.Count > 500)
                                ResultList.Items.RemoveAt(ResultList.Items.Count - 1);

                            SetStatus($"批量分析中... {capturedIndex + 1}/{totalImages}");
                        });
                    }
                    catch (Exception ex)
                    {
                        Dispatcher.InvokeAsync(() =>
                            AddLog($"[错误] 处理失败 {fileName}: {ex.Message}", LogLevel.Error));
                    }
                }
            }, token);

            sw.Stop();
            BtnStopBatch.IsEnabled = false;

            // 释放算法资源
            algo.Dispose();

            var summary = $"批量分析完成: {_okCount} OK, {_ngCount} NG, 总计 {totalImages} 张, 耗时 {sw.Elapsed.TotalSeconds:F1}s";
            AddLog(summary);
            SetStatus(summary);
        }

        private void OnStopBatch(object sender, RoutedEventArgs e)
        {
            _batchCts?.Cancel();
            SetStatus("正在停止批量分析...");
        }

        // ─────────────────────────── 算法列表 ───────────────────────────

        private void RefreshAlgorithmList()
        {
            AlgorithmSelector.Items.Clear();
            foreach (var id in _algoFactory.AvailableAlgorithms.OrderBy(x => x))
            {
                var info = _algoFactory.GetMetadata(id);
                AlgorithmSelector.Items.Add($"{id} - {info?.Name ?? id}");
            }

            if (AlgorithmSelector.Items.Count > 0)
                AlgorithmSelector.SelectedIndex = 0;
        }

        private void OnRefreshAlgorithms(object sender, RoutedEventArgs e)
        {
            RefreshAlgorithmList();
            AddLog("算法列表已刷新");
        }

        private void OnAlgorithmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AlgorithmSelector.SelectedIndex < 0) return;

            var algorithmId = _algoFactory.AvailableAlgorithms
                .OrderBy(x => x)
                .ElementAtOrDefault(AlgorithmSelector.SelectedIndex);

            if (algorithmId == null) return;

            _currentAlgorithmInfo = _algoFactory.GetMetadata(algorithmId);
            _algorithmParams.Clear();

            AlgorithmParamsPanel.Children.Clear();

            if (_currentAlgorithmInfo?.Parameters == null || _currentAlgorithmInfo.Parameters.Count == 0)
            {
                AlgorithmParamsPanel.Children.Add(new TextBlock
                {
                    Text = "该算法无可配置参数",
                    Foreground = Brushes.Gray,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 20)
                });
                return;
            }

            foreach (var param in _currentAlgorithmInfo.Parameters)
            {
                // 设置默认值
                if (param.DefaultValue != null)
                    _algorithmParams[param.Key] = param.DefaultValue;

                var label = new TextBlock
                {
                    Text = param.DisplayName,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA)),
                    FontSize = 11,
                    Margin = new Thickness(0, 6, 0, 2)
                };
                AlgorithmParamsPanel.Children.Add(label);

                if (!string.IsNullOrEmpty(param.Description))
                {
                    var desc = new TextBlock
                    {
                        Text = param.Description,
                        Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66)),
                        FontSize = 10,
                        Margin = new Thickness(0, 0, 0, 4)
                    };
                    AlgorithmParamsPanel.Children.Add(desc);
                }

                switch (param.ParamType)
                {
                    case AlgorithmParamType.Double:
                    case AlgorithmParamType.Int:
                        var sliderPanel = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                        var textBox = new TextBox
                        {
                            Width = 60,
                            FontSize = 11,
                            Background = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                            Text = param.DefaultValue?.ToString() ?? "0"
                        };
                        textBox.TextChanged += (s, e) =>
                        {
                            if (double.TryParse(textBox.Text, out var val))
                                _algorithmParams[param.Key] = val;
                        };
                        DockPanel.SetDock(textBox, Dock.Right);
                        sliderPanel.Children.Add(textBox);

                        var slider = new Slider
                        {
                            Minimum = param.Min ?? 0,
                            Maximum = param.Max ?? 255,
                            Value = param.DefaultValue is double d ? d : 0,
                            Margin = new Thickness(4, 0, 4, 0)
                        };
                        slider.ValueChanged += (s, e) =>
                        {
                            textBox.Text = param.ParamType == AlgorithmParamType.Int
                                ? ((int)e.NewValue).ToString()
                                : e.NewValue.ToString("F2");
                            _algorithmParams[param.Key] = e.NewValue;
                        };
                        sliderPanel.Children.Add(slider);
                        AlgorithmParamsPanel.Children.Add(sliderPanel);
                        break;

                    case AlgorithmParamType.Bool:
                        var checkBox = new CheckBox
                        {
                            Content = param.DisplayName,
                            IsChecked = param.DefaultValue is true,
                            Foreground = Brushes.White,
                            Margin = new Thickness(0, 0, 0, 4)
                        };
                        checkBox.Checked += (s, e) => _algorithmParams[param.Key] = true;
                        checkBox.Unchecked += (s, e) => _algorithmParams[param.Key] = false;
                        AlgorithmParamsPanel.Children.Add(checkBox);
                        break;

                    case AlgorithmParamType.Enum:
                        var comboBox = new ComboBox
                        {
                            Background = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                            FontSize = 11,
                            Margin = new Thickness(0, 0, 0, 4)
                        };
                        if (param.Options != null)
                        {
                            foreach (var opt in param.Options)
                                comboBox.Items.Add(opt);
                            if (comboBox.Items.Count > 0)
                                comboBox.SelectedIndex = 0;
                        }
                        comboBox.SelectionChanged += (s, e) =>
                        {
                            if (comboBox.SelectedItem != null)
                                _algorithmParams[param.Key] = comboBox.SelectedItem.ToString()!;
                        };
                        AlgorithmParamsPanel.Children.Add(comboBox);
                        break;

                    case AlgorithmParamType.FilePath:
                        var filePanel = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                        var fileBox = new TextBox
                        {
                            FontSize = 11,
                            Background = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                            Text = param.DefaultValue?.ToString() ?? ""
                        };
                        fileBox.TextChanged += (s, e) => _algorithmParams[param.Key] = fileBox.Text;
                        var browseBtn = new Button
                        {
                            Content = "...",
                            Width = 30,
                            Margin = new Thickness(4, 0, 0, 0),
                            Background = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55))
                        };
                        browseBtn.Click += (s, e) =>
                        {
                            var dlg = new OpenFileDialog();
                            if (dlg.ShowDialog() == true)
                                fileBox.Text = dlg.FileName;
                        };
                        DockPanel.SetDock(browseBtn, Dock.Right);
                        filePanel.Children.Add(browseBtn);
                        filePanel.Children.Add(fileBox);
                        AlgorithmParamsPanel.Children.Add(filePanel);
                        break;

                    default:
                        var defaultBox = new TextBox
                        {
                            FontSize = 11,
                            Background = new SolidColorBrush(Color.FromRgb(0x3F, 0x3F, 0x46)),
                            Foreground = Brushes.White,
                            BorderBrush = new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)),
                            Text = param.DefaultValue?.ToString() ?? "",
                            Margin = new Thickness(0, 0, 0, 4)
                        };
                        defaultBox.TextChanged += (s, e) => _algorithmParams[param.Key] = defaultBox.Text;
                        AlgorithmParamsPanel.Children.Add(defaultBox);
                        break;
                }
            }
        }

        // ─────────────────────────── 插件 ───────────────────────────

        private void OnPluginManager(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new Dialogs.PluginManagerWindow(_algoFactory)
                {
                    Owner = this
                };
                dlg.ShowDialog();
                AddLog("已打开插件管理器");
            }
            catch (Exception ex)
            {
                AddLog($"[错误] 打开插件管理器失败: {ex.Message}", LogLevel.Error);
                MessageBox.Show(this, ex.Message, "插件管理器",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ─────────────────────────── 日志 ───────────────────────────

        private void OnClearLog(object sender, RoutedEventArgs e) => LogList.Items.Clear();

        private void AddLog(string msg, LogLevel level = LogLevel.Info)
            => _bus.Publish(new LogMessage { Source = "UI", Content = msg, Level = level });

        private void OnLogMessage(LogMessage msg)
        {
            Dispatcher.InvokeAsync(() =>
            {
                var prefix = msg.Level switch
                {
                    LogLevel.Warning => "[W]",
                    LogLevel.Error => "[E]",
                    LogLevel.Debug => "[D]",
                    _ => "[I]"
                };
                var entry = $"[{msg.Timestamp:HH:mm:ss.fff}]{prefix}[{msg.Source}] {msg.Content}";
                LogList.Items.Add(entry);
                LogList.ScrollIntoView(entry);
            });
        }

        // ─────────────────────────── 检测结果 ────────────────────────────────

        private void OnClearResultStats(object sender, RoutedEventArgs e)
        {
            _okCount = 0;
            _ngCount = 0;
            _sn = 0;
            _defectStats.Clear();
            OkCount.Text = "0";
            NgCount.Text = "0";
            TotalCount.Text = "0";
            YieldRate.Text = "—";
            ResultList.Items.Clear();
            DefectStatsList.Items.Clear();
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
                Title = "导出检测结果",
                Filter = "CSV 文件 (*.csv)|*.csv",
                FileName = $"results_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                DefaultExt = ".csv"
            };
            if (dlg.ShowDialog(this) != true) return;

            try
            {
                using var writer = new System.IO.StreamWriter(dlg.FileName, false, System.Text.Encoding.UTF8);
                writer.WriteLine("序号,时间,文件,结果,缺陷分类,耗时ms");
                foreach (ResultItem item in ResultList.Items)
                    writer.WriteLine($"{item.Sn},{item.Time},{CsvEscape(item.FileName)},{item.Result},{CsvEscape(item.Defect)},{item.ElapsedMs}");
                AddLog($"结果已导出: {dlg.FileName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "导出失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string CsvEscape(string v)
            => v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;

        private void UpdateResultOverlays(AlgorithmResult result)
        {
            if (result.IsOk)
            {
                ImageViewer.ClearOverlays();
                return;
            }

            var overlays = new List<Controls.OverlayItem>();

            // 如果算法在 Data["Rect"] 中写入了矩形坐标（x,y,w,h 均为 double）
            if (result.Data.TryGetValue("Rect", out var rectObj)
                && rectObj is double[] rc && rc.Length >= 4)
            {
                overlays.Add(new Controls.OverlayItem
                {
                    Bounds = new Rect(rc[0], rc[1], rc[2], rc[3]),
                    Label = result.DefectType ?? "NG",
                    IsOk = false
                });
            }
            else
            {
                // 显示全图 NG 标识
                overlays.Add(new Controls.OverlayItem
                {
                    Bounds = new Rect(4, 4, 80, 20),
                    Label = result.DefectType ?? "NG",
                    IsOk = false,
                    Shape = Controls.OverlayShape.Rectangle
                });
            }

            ImageViewer.SetOverlays(overlays);
        }

        // ─────────────────────────── 帮助 ───────────────────────────

        private void OnHelp(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(this,
                "VAP 离线视觉算法分析平台\n\n" +
                "使用说明:\n\n" +
                "1. 将算法 DLL 放入 Plugins/ 目录\n" +
                "2. 新建或打开解决方案\n" +
                "3. 在「算法参数」标签页选择算法并调整参数\n" +
                "4. 打开图像文件或文件夹进行分析\n\n" +
                "快捷键:\n" +
                "Ctrl+N  新建解决方案\n" +
                "Ctrl+O  打开解决方案\n" +
                "Ctrl+S  保存解决方案",
                "使用说明", MessageBoxButton.OK, MessageBoxImage.Information);
            SetStatus("已打开使用说明");
        }

        private void OnAbout(object sender, ExecutedRoutedEventArgs e)
        {
            MessageBox.Show(this,
                "VAP - 离线视觉算法分析平台\n版本: 1.0.0\n\n苏州元数制导智能科技有限公司",
                "关于 VAP", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnExit(object sender, RoutedEventArgs e) => Close();

        // ─────────────────────────── 辅助 ───────────────────────────

        private void SetStatus(string msg) => StatusText.Text = msg;
    }

    internal enum RunState { Stopped, Running, Single, Debug, Paused }

    /// <summary>结果列表行视图模型</summary>
    internal sealed class ResultItem
    {
        public int Sn { get; set; }
        public string Time { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public Brush ResultColor { get; set; } = Brushes.White;
        public string Defect { get; set; } = string.Empty;
        public string ElapsedMs { get; set; } = string.Empty;
        public bool IsOk { get; set; }
    }

    /// <summary>缺陷分类统计行视图模型</summary>
    internal sealed class DefectStatItem
    {
        public string DefectClass { get; set; } = string.Empty;
        public int Count { get; set; }
        public string Ratio { get; set; } = string.Empty;
    }

    internal enum TreeNodeKind { Solution, Engine, View, Algorithm, AlgoFactory }

    internal sealed class TreeNodeTag
    {
        public TreeNodeKind Kind { get; init; }
        public string Id { get; init; } = "";
        public string? ParentId { get; init; }
        public string? GrandParentId { get; init; }
    }
}
