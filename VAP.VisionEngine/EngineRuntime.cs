using System.Diagnostics;
using VAP.Core.Imaging;
using VAP.Core.Interfaces;
using VAP.Core.Models;
using VAP.Core.Solution.Models;

namespace VAP.VisionEngine;

/// <summary>引擎运行状态</summary>
public enum EngineState { Idle, Running, Error }

/// <summary>
/// 单个视觉引擎的运行时封装。
/// 持有对应的 <see cref="EngineConfig"/>，管理启动/停止生命周期，
/// 并对每个 <see cref="ViewConfig"/> 执行完整检测流程：
/// 预处理 → 算法链 → 结果判定 → 发布事件。
/// </summary>
public sealed class EngineRuntime
{
    private EngineState _state = EngineState.Idle;

    /// <summary>算法解析委托（由 EngineRuntimeManager 注入）</summary>
    private readonly Func<string, IAlgorithm?>? _algorithmResolver;

    // ── 属性 & 事件 ───────────────────────────────────────────────

    /// <summary>对应的配置（外部可热替换以应用新配置）</summary>
    public EngineConfig Config { get; set; }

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

    public event EventHandler?                StateChanged;
    public event EventHandler<ViewInspectionResult>? ViewInspected;

    // ── 构造 ─────────────────────────────────────────────────────

    public EngineRuntime(EngineConfig config, Func<string, IAlgorithm?>? algorithmResolver = null)
    {
        Config              = config;
        _algorithmResolver  = algorithmResolver;
    }

    // ── 生命周期 ──────────────────────────────────────────────────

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

    // ── 检测流程 ──────────────────────────────────────────────────

    /// <summary>
    /// 对指定画面执行完整检测流程：
    /// 1. 图像预处理（格式转换等）
    /// 2. 按顺序执行算法链（跳过 Enabled=false 的项）
    /// 3. 结果判定（全部算法 IsOk=true → OK，任意失败 → NG）
    /// 4. 触发 <see cref="ViewInspected"/> 事件
    /// </summary>
    public ViewInspectionResult ProcessView(ViewConfig view, ImageData image)
    {
        var sw      = Stopwatch.StartNew();
        var results = new List<AlgorithmResult>();

        // ── 预处理 ────────────────────────────────────────────────
        var processed = ImagePreprocessor.Apply(image, view.InspectionParams);

        // ── 算法链 ────────────────────────────────────────────────
        foreach (var entry in view.AlgorithmChain)
        {
            if (!entry.Enabled) continue;

            if (string.IsNullOrEmpty(entry.AlgorithmId))
            {
                results.Add(new AlgorithmResult
                {
                    IsOk       = false,
                    DefectType = $"算法未配置: {entry.Name}",
                    Score      = 0
                });
                continue;
            }

            var algo = _algorithmResolver?.Invoke(entry.AlgorithmId);
            if (algo is null)
            {
                results.Add(new AlgorithmResult
                {
                    IsOk       = false,
                    DefectType = $"未找到算法: {entry.AlgorithmId}",
                    Score      = 0
                });
                continue;
            }

            // 将 AlgorithmEntry.Params（可空值字典）转为算法上下文参数
            var ctx = processed.ToAlgorithmContext(
                entry.Params.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value ?? (object)string.Empty));

            AlgorithmResult r;
            try
            {
                r = algo.Execute(ctx);
            }
            catch (Exception ex)
            {
                r = new AlgorithmResult
                {
                    IsOk       = false,
                    DefectType = $"执行异常: {ex.Message}",
                    Score      = 0
                };
            }

            r.Data["algorithmName"] = entry.Name;
            r.Data["algorithmId"]   = entry.AlgorithmId;
            results.Add(r);
        }

        // ── 结果判定 ──────────────────────────────────────────────
        bool isOk = view.InspectionParams.JudgmentMode switch
        {
            "AnyPass" =>
                results.Count == 0 || results.Any(r => r.IsOk),
            "ScoreThreshold" =>
                results.Count == 0 ||
                results.Average(r => r.Score) >= view.InspectionParams.ScoreThreshold,
            _ => // AllPass（默认）
                results.Count == 0 || results.All(r => r.IsOk),
        };

        sw.Stop();

        var viewResult = new ViewInspectionResult
        {
            EngineId         = Config.Id,
            ViewId           = view.Id,
            ViewName         = view.Name,
            Timestamp        = DateTime.Now,
            IsOk             = isOk,
            Image            = processed,
            AlgorithmResults = results,
            ElapsedMs        = sw.Elapsed.TotalMilliseconds,
        };

        ViewInspected?.Invoke(this, viewResult);
        return viewResult;
    }

    // ── 辅助 ─────────────────────────────────────────────────────

    /// <summary>
    /// 解析画面的有效相机 ID。
    /// 优先取 ViewConfig.CameraId；为 null 时继承 EngineConfig.CameraId。
    /// </summary>
    public string? ResolveCamera(ViewConfig view)
        => view.CameraId ?? Config.CameraId;
}

// ── 画面检测结果 ──────────────────────────────────────────────────

/// <summary>单画面的完整检测结果（包含处理后图像及算法链结果）</summary>
public sealed class ViewInspectionResult
{
    public string    EngineId         { get; init; } = string.Empty;
    public string    ViewId           { get; init; } = string.Empty;
    public string    ViewName         { get; init; } = string.Empty;
    public DateTime  Timestamp        { get; init; }
    public bool      IsOk             { get; init; }
    public double    ElapsedMs        { get; init; }
    public ImageData Image            { get; init; } = null!;
    public List<AlgorithmResult> AlgorithmResults { get; init; } = new();
}
