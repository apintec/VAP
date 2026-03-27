namespace VAP.Core.Solution.Models;

/// <summary>画面的采集与检测参数</summary>
public sealed class InspectionParams
{
    /// <summary>曝光时间（微秒）</summary>
    public int ExposureUs { get; set; } = 10_000;

    /// <summary>增益（dB）</summary>
    public double GainDb { get; set; } = 0;

    /// <summary>触发频率（Hz，仅连续模式有效）</summary>
    public int TriggerFreqHz { get; set; } = 10;

    /// <summary>触发模式：Software / Hardware / Continuous</summary>
    public string TriggerMode { get; set; } = "Software";

    /// <summary>像素格式：Mono8 / BayerRG8 / RGB8</summary>
    public string PixelFormat { get; set; } = "Mono8";

    /// <summary>
    /// 判定模式：
    /// <list type="bullet">
    ///   <item><term>AllPass</term><description>所有已启用算法均通过 → OK（默认）</description></item>
    ///   <item><term>AnyPass</term><description>至少一个算法通过 → OK</description></item>
    ///   <item><term>ScoreThreshold</term><description>所有算法平均评分 ≥ ScoreThreshold → OK</description></item>
    /// </list>
    /// </summary>
    public string JudgmentMode { get; set; } = "AllPass";

    /// <summary>ScoreThreshold 模式下的通过阈值 [0, 1]，默认 0.5</summary>
    public double ScoreThreshold { get; set; } = 0.5;

    /// <summary>判定结果判定条件（OK 条件表达式，保留扩展）</summary>
    public string? JudgeCondition { get; set; }
}
