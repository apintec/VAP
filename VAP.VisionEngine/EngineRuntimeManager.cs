using VAP.Algorithm;
using VAP.Core.Imaging;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Core.Models;
using VAP.Core.Solution;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

/// <summary>引擎运行模式</summary>
public enum EngineRunMode
{
    /// <summary>连续自动处理所有到达的图像</summary>
    Auto,
    /// <summary>只处理下一批图像（一轮），完成后自动停止</summary>
    Single,
    /// <summary>图像进入等待队列，等待 StepForward() 逐步处理</summary>
    Debug
}

/// <summary>
/// 视觉引擎运行时管理器。
/// <list type="bullet">
///   <item>订阅 <see cref="SolutionManager.SolutionChanged"/> → 按当前解决方案重建运行时列表</item>
///   <item>订阅 <see cref="ImageDataMessage"/> → 将图像路由到绑定了对应相机的运行时</item>
///   <item>每次画面检测完成后发布 <see cref="InspectionResultMessage"/> 到消息总线</item>
/// </list>
/// </summary>
public sealed class EngineRuntimeManager
{
    private readonly IMessageBus         _bus;
    private readonly SolutionManager     _solution;
    private readonly AlgorithmFactory    _factory;
    private readonly List<EngineRuntime> _runtimes    = new();
    private readonly object              _lock        = new();
    private int                          _sn          = 0;   // 全局序列号

    // ── 调试队列 ─────────────────────────────────────────────────

    private readonly Queue<(EngineRuntime Runtime, ViewConfig View, ImageData Image)> _debugQueue = new();
    private readonly object _debugLock = new();

    // ── 运行模式 ──────────────────────────────────────────────────

    // volatile 保证多线程可见性（OnImageData 可能在消息总线线程上并发调用）
    private volatile int _runModeInt = (int)EngineRunMode.Auto;
    private EngineRunMode _runMode
    {
        get => (EngineRunMode)_runModeInt;
        set => System.Threading.Volatile.Write(ref _runModeInt, (int)value);
    }

    /// <summary>当前运行模式</summary>
    public EngineRunMode RunMode => _runMode;

    // ── 对外事件 ──────────────────────────────────────────────────

    /// <summary>运行时列表重建后触发</summary>
    public event EventHandler? RuntimesRebuilt;

    /// <summary>某画面检测完成时触发（含处理后图像及算法结果）</summary>
    public event EventHandler<ViewInspectionResult>? ViewInspected;

    /// <summary>调试队列长度变化时触发（供 UI 显示"队列中 N 帧"）</summary>
    public event EventHandler<int>? DebugQueueChanged;

    // ── 构造 ─────────────────────────────────────────────────────

    public EngineRuntimeManager(IMessageBus bus, SolutionManager solution, AlgorithmFactory factory)
    {
        _bus      = bus;
        _solution = solution;
        _factory  = factory;

        _solution.SolutionChanged += OnSolutionChanged;
        _bus.Subscribe<ImageDataMessage>(OnImageData);
    }

    // ── 快照 & 查找 ───────────────────────────────────────────────

    public IReadOnlyList<EngineRuntime> Runtimes
    {
        get { lock (_lock) return _runtimes.ToList(); }
    }

    public EngineRuntime? GetRuntime(string engineId)
    {
        lock (_lock) return _runtimes.Find(r => r.Config.Id == engineId);
    }

    // ── 批量控制 ──────────────────────────────────────────────────

    public void StartAll()  { foreach (var rt in Runtimes) rt.Start(); }
    public void StopAll()
    {
        foreach (var rt in Runtimes) rt.Stop();
        // 清空调试队列
        lock (_debugLock) { _debugQueue.Clear(); }
        DebugQueueChanged?.Invoke(this, 0);
    }
    public void StartEngine(string id) => GetRuntime(id)?.Start();
    public void StopEngine(string id)  => GetRuntime(id)?.Stop();

    /// <summary>
    /// 以指定模式启动所有引擎。
    /// </summary>
    public void StartAll(EngineRunMode mode)
    {
        _runMode = mode;
        lock (_debugLock) { _debugQueue.Clear(); }
        StartAll();
    }

    /// <summary>
    /// 单次执行：处理下一批到来的图像后自动停止。
    /// </summary>
    public void RunOnce()
    {
        _runMode = EngineRunMode.Single;
        lock (_debugLock) { _debugQueue.Clear(); }
        StartAll();
    }

    /// <summary>
    /// 调试模式单步：从队列取出一个待处理项并执行。
    /// </summary>
    /// <returns>true = 成功处理一帧；false = 队列为空</returns>
    public bool StepForward()
    {
        (EngineRuntime rt, ViewConfig view, ImageData image) item;
        lock (_debugLock)
        {
            if (_debugQueue.Count == 0) return false;
            item = _debugQueue.Dequeue();
            DebugQueueChanged?.Invoke(this, _debugQueue.Count);
        }
        item.rt.ProcessView(item.view, item.image);
        return true;
    }

    /// <summary>调试队列中等待处理的帧数</summary>
    public int DebugQueueDepth { get { lock (_debugLock) return _debugQueue.Count; } }

    /// <summary>
    /// 基于当前解决方案立即重建运行时列表（引擎配置结构变更后调用）。
    /// </summary>
    public void RebuildRuntimes() => OnSolutionChanged(this, _solution.Current);

    /// <summary>重置全局序列号（开始新的检测会话时调用）</summary>
    public void ResetSn() => System.Threading.Interlocked.Exchange(ref _sn, 0);

    // ── 解决方案变更 → 重建运行时 ─────────────────────────────────

    private void OnSolutionChanged(object? sender, SolutionFile? solution)
    {
        lock (_lock)
        {
            foreach (var rt in _runtimes)
            {
                rt.Stop();
                rt.ViewInspected -= OnViewInspected;
            }
            _runtimes.Clear();

            if (solution is null) return;

            foreach (var cfg in solution.Engines)
            {
                var rt = new EngineRuntime(cfg, _factory.Create);
                rt.ViewInspected += OnViewInspected;
                _runtimes.Add(rt);
            }
        }

        RuntimesRebuilt?.Invoke(this, EventArgs.Empty);
    }

    // ── 图像路由 ──────────────────────────────────────────────────

    private void OnImageData(ImageDataMessage msg)
    {
        var cameraId = msg.Image.SourceCameraId;
        if (string.IsNullOrEmpty(cameraId)) return;

        List<EngineRuntime> snapshot;
        lock (_lock) snapshot = _runtimes.ToList();

        // 收集所有匹配的 (引擎运行时, 画面) 对
        var matched = new List<(EngineRuntime rt, ViewConfig view)>();
        foreach (var rt in snapshot)
        {
            if (rt.State != EngineState.Running) continue;
            foreach (var view in rt.Config.Views)
            {
                if (rt.ResolveCamera(view) == cameraId)
                    matched.Add((rt, view));
            }
        }
        if (matched.Count == 0) return;

        switch (_runMode)
        {
            case EngineRunMode.Auto:
                foreach (var (rt, view) in matched)
                    rt.ProcessView(view, msg.Image);
                break;

            case EngineRunMode.Single:
                // 原子地"领取"本次单次执行机会：若已被其他线程先行处理则跳过
                if (System.Threading.Interlocked.CompareExchange(
                        ref _runModeInt,
                        (int)EngineRunMode.Auto,
                        (int)EngineRunMode.Single) != (int)EngineRunMode.Single)
                    break;
                // 处理本次图像后立即停止
                foreach (var (rt, view) in matched)
                    rt.ProcessView(view, msg.Image);
                StopAll();
                SingleRunCompleted?.Invoke(this, EventArgs.Empty);
                break;

            case EngineRunMode.Debug:
                // 将匹配的画面排入调试队列
                lock (_debugLock)
                {
                    foreach (var (rt, view) in matched)
                        _debugQueue.Enqueue((rt, view, msg.Image));
                    DebugQueueChanged?.Invoke(this, _debugQueue.Count);
                }
                break;
        }
    }

    /// <summary>单次执行完成后触发（引擎已自动停止）</summary>
    public event EventHandler? SingleRunCompleted;

    // ── 检测结果转发 ──────────────────────────────────────────────

    private void OnViewInspected(object? sender, ViewInspectionResult vr)
    {
        var sn = System.Threading.Interlocked.Increment(ref _sn);

        // 转换为通用 InspectionResult 并发布到消息总线
        _bus.Publish(new InspectionResultMessage
        {
            EngineId = vr.EngineId,
            Result   = new InspectionResult
            {
                Sn               = sn,
                EngineId         = vr.EngineId,
                ViewId           = vr.ViewId,
                ViewName         = vr.ViewName,
                Timestamp        = vr.Timestamp,
                IsOk             = vr.IsOk,
                ElapsedMs        = vr.ElapsedMs,
                AlgorithmResults = vr.AlgorithmResults,
            }
        });

        ViewInspected?.Invoke(this, vr);
    }
}
