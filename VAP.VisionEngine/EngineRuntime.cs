using VAP.Core.Imaging;
using VAP.Core.Models;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

/// <summary>引擎运行状态</summary>
public enum EngineState
{
    Idle,
    Running,
    Error
}

/// <summary>
/// 单个视觉引擎的运行时封装。
/// 持有对应的 <see cref="EngineConfig"/>，管理启动/停止生命周期，
/// 并对每个 <see cref="ViewConfig"/> 执行检测（Phase 4.2 补充算法链）。
/// </summary>
public sealed class EngineRuntime
{
    private EngineState _state = EngineState.Idle;

    /// <summary>对应的配置快照（外部可随时替换以应用新配置）</summary>
    public EngineConfig Config { get; set; }

    /// <summary>当前运行状态</summary>
    public EngineState State
    {
        get => _state;
        private set
        {
            if (_state == value) return;
            _state = value;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>状态变化时触发（可在任意线程）</summary>
    public event EventHandler? StateChanged;

    /// <summary>某个画面检测完成时触发</summary>
    public event EventHandler<ViewInspectionResult>? ViewInspected;

    public EngineRuntime(EngineConfig config)
    {
        Config = config;
    }

    // ── 生命周期 ──────────────────────────────────────────────

    public void Start()
    {
        if (!Config.Enabled || State == EngineState.Running) return;
        State = EngineState.Running;
    }

    public void Stop()
    {
        if (State == EngineState.Idle) return;
        State = EngineState.Idle;
    }

    // ── 检测入口 ──────────────────────────────────────────────

    /// <summary>
    /// 对指定画面执行检测，返回结果并触发 <see cref="ViewInspected"/> 事件。
    /// Phase 4.2 将在此处接入算法链；当前为存根，始终返回 OK。
    /// </summary>
    public ViewInspectionResult ProcessView(ViewConfig view, ImageData image)
    {
        var result = new ViewInspectionResult
        {
            EngineId  = Config.Id,
            ViewId    = view.Id,
            Timestamp = DateTime.Now,
            IsOk      = true,           // 存根：Phase 4.2 替换为真实检测
            Image     = image,
        };

        ViewInspected?.Invoke(this, result);
        return result;
    }

    /// <summary>
    /// 获取画面对应的有效相机 ID（null = 未绑定）。
    /// 优先取 ViewConfig.CameraId；为 null 时继承 EngineConfig.CameraId。
    /// </summary>
    public string? ResolveCamera(ViewConfig view)
        => view.CameraId ?? Config.CameraId;
}

/// <summary>单画面检测结果</summary>
public sealed class ViewInspectionResult
{
    public string    EngineId  { get; init; } = string.Empty;
    public string    ViewId    { get; init; } = string.Empty;
    public DateTime  Timestamp { get; init; }
    public bool      IsOk      { get; init; }
    public ImageData Image     { get; init; } = null!;
    public List<AlgorithmResult> AlgorithmResults { get; init; } = new();
}
