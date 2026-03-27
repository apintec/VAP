using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Core.Solution;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

/// <summary>
/// 视觉引擎运行时管理器。
/// <list type="bullet">
///   <item>订阅 <see cref="SolutionManager.SolutionChanged"/> → 按当前解决方案重建运行时列表</item>
///   <item>订阅 <see cref="ImageDataMessage"/> → 将图像路由到绑定了对应相机的运行时</item>
///   <item>暴露 StartAll / StopAll / StartEngine / StopEngine / GetRuntime 方法供 UI 调用</item>
/// </list>
/// </summary>
public sealed class EngineRuntimeManager
{
    private readonly IMessageBus      _bus;
    private readonly SolutionManager  _solution;
    private readonly List<EngineRuntime> _runtimes = new();
    private readonly object _lock = new();

    // ── 对外事件 ──────────────────────────────────────────────

    /// <summary>运行时列表重建后触发（切换解决方案时）</summary>
    public event EventHandler? RuntimesRebuilt;

    /// <summary>某画面检测完成时触发</summary>
    public event EventHandler<ViewInspectionResult>? ViewInspected;

    // ── 构造 ─────────────────────────────────────────────────

    public EngineRuntimeManager(IMessageBus bus, SolutionManager solution)
    {
        _bus      = bus;
        _solution = solution;

        _solution.SolutionChanged += OnSolutionChanged;
        _bus.Subscribe<ImageDataMessage>(OnImageData);
    }

    // ── 只读快照 ─────────────────────────────────────────────

    /// <summary>当前全部运行时（只读快照，线程安全）</summary>
    public IReadOnlyList<EngineRuntime> Runtimes
    {
        get { lock (_lock) return _runtimes.ToList(); }
    }

    /// <summary>按引擎 ID 查找运行时</summary>
    public EngineRuntime? GetRuntime(string engineId)
    {
        lock (_lock) return _runtimes.Find(r => r.Config.Id == engineId);
    }

    // ── 批量控制 ─────────────────────────────────────────────

    public void StartAll()
    {
        foreach (var rt in Runtimes) rt.Start();
    }

    public void StopAll()
    {
        foreach (var rt in Runtimes) rt.Stop();
    }

    public void StartEngine(string engineId)  => GetRuntime(engineId)?.Start();
    public void StopEngine(string engineId)   => GetRuntime(engineId)?.Stop();

    // ── 解决方案变更 → 重建运行时 ─────────────────────────────

    private void OnSolutionChanged(object? sender, SolutionFile? solution)
    {
        lock (_lock)
        {
            // 停止并清理旧运行时
            foreach (var rt in _runtimes)
            {
                rt.Stop();
                rt.ViewInspected -= OnViewInspected;
            }
            _runtimes.Clear();

            if (solution is null) return;

            foreach (var engineCfg in solution.Engines)
            {
                var rt = new EngineRuntime(engineCfg);
                rt.ViewInspected += OnViewInspected;
                _runtimes.Add(rt);
            }
        }

        RuntimesRebuilt?.Invoke(this, EventArgs.Empty);
    }

    // ── 图像路由 ─────────────────────────────────────────────

    private void OnImageData(ImageDataMessage msg)
    {
        var cameraId = msg.Image.SourceCameraId;
        if (string.IsNullOrEmpty(cameraId)) return;

        List<EngineRuntime> snapshot;
        lock (_lock) snapshot = _runtimes.ToList();

        foreach (var rt in snapshot)
        {
            if (rt.State != EngineState.Running) continue;

            foreach (var view in rt.Config.Views)
            {
                var resolved = rt.ResolveCamera(view);
                if (resolved == cameraId)
                    rt.ProcessView(view, msg.Image);
            }
        }
    }

    private void OnViewInspected(object? sender, ViewInspectionResult result)
        => ViewInspected?.Invoke(this, result);
}
