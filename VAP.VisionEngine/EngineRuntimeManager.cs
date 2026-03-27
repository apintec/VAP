using VAP.Algorithm;
using VAP.Core.Messaging;
using VAP.Core.Messaging.Messages;
using VAP.Core.Models;
using VAP.Core.Solution;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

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
    private readonly List<EngineRuntime> _runtimes = new();
    private readonly object              _lock     = new();

    // ── 对外事件 ──────────────────────────────────────────────────

    /// <summary>运行时列表重建后触发</summary>
    public event EventHandler? RuntimesRebuilt;

    /// <summary>某画面检测完成时触发（含处理后图像及算法结果）</summary>
    public event EventHandler<ViewInspectionResult>? ViewInspected;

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
    public void StopAll()   { foreach (var rt in Runtimes) rt.Stop();  }
    public void StartEngine(string id) => GetRuntime(id)?.Start();
    public void StopEngine(string id)  => GetRuntime(id)?.Stop();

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

        foreach (var rt in snapshot)
        {
            if (rt.State != EngineState.Running) continue;

            foreach (var view in rt.Config.Views)
            {
                if (rt.ResolveCamera(view) == cameraId)
                    rt.ProcessView(view, msg.Image);
            }
        }
    }

    // ── 检测结果转发 ──────────────────────────────────────────────

    private void OnViewInspected(object? sender, ViewInspectionResult vr)
    {
        // 转换为通用 InspectionResult 并发布到消息总线
        _bus.Publish(new InspectionResultMessage
        {
            EngineId = vr.EngineId,
            Result   = new InspectionResult
            {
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
