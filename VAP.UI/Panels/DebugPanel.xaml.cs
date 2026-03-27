using System.Windows.Controls;
using System.Windows.Media;
using VAP.VisionEngine;

namespace VAP.UI.Panels;

/// <summary>
/// 调试面板 — 显示调试模式队列状态及每次单步执行后的算法链详情。
/// </summary>
public partial class DebugPanel : UserControl
{
    private int _stepCount;

    public DebugPanel()
    {
        InitializeComponent();
    }

    // ── 公共方法 ─────────────────────────────────────────────

    /// <summary>更新运行模式标签</summary>
    public void SetMode(string modeLabel) => ModeText.Text = modeLabel;

    /// <summary>更新调试队列深度显示</summary>
    public void SetQueueDepth(int depth) => QueueDepthText.Text = depth.ToString();

    /// <summary>将单步结果加载到面板</summary>
    public void ShowStepResult(ViewInspectionResult vr)
    {
        _stepCount++;
        StepCountText.Text = _stepCount.ToString();

        // 步骤信息行
        StepInfoBorder.Visibility = System.Windows.Visibility.Visible;
        StepViewText.Text    = vr.ViewName;
        StepTimeText.Text    = vr.Timestamp.ToString("HH:mm:ss.fff");
        StepElapsedText.Text = $"{vr.ElapsedMs:F1} ms";

        if (vr.IsOk)
        {
            StepResultBadge.Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x3A, 0x1A));
            StepResultText.Text       = "OK";
            StepResultText.Foreground = new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E));
        }
        else
        {
            StepResultBadge.Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x1A, 0x1A));
            StepResultText.Text       = "NG";
            StepResultText.Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0x52, 0x52));
        }

        // 算法链结果列表
        AlgoResultList.Items.Clear();
        for (int i = 0; i < vr.AlgorithmResults.Count; i++)
        {
            var r = vr.AlgorithmResults[i];
            AlgoResultList.Items.Add(new AlgoResultRow
            {
                Index       = i + 1,
                Name        = r.Data.TryGetValue("algorithmName", out var n) ? n?.ToString() ?? "—" : "—",
                AlgorithmId = r.Data.TryGetValue("algorithmId",   out var id) ? id?.ToString() ?? "—" : "—",
                Result      = r.IsOk ? "OK" : "NG",
                ResultColor = r.IsOk
                    ? new SolidColorBrush(Color.FromRgb(0x4E, 0xC9, 0x4E))
                    : new SolidColorBrush(Color.FromRgb(0xE0, 0x52, 0x52)),
                Score       = $"{r.Score:F3}",
                DefectType  = r.DefectType ?? string.Empty,
            });
        }
    }

    /// <summary>重置步数和结果（停止时调用）</summary>
    public void Reset()
    {
        _stepCount = 0;
        StepCountText.Text        = "0";
        QueueDepthText.Text       = "0";
        StepInfoBorder.Visibility = System.Windows.Visibility.Collapsed;
        AlgoResultList.Items.Clear();
    }

    // ── 视图模型 ─────────────────────────────────────────────

    private sealed class AlgoResultRow
    {
        public int    Index       { get; init; }
        public string Name        { get; init; } = string.Empty;
        public string AlgorithmId { get; init; } = string.Empty;
        public string Result      { get; init; } = string.Empty;
        public Brush  ResultColor { get; init; } = Brushes.White;
        public string Score       { get; init; } = string.Empty;
        public string DefectType  { get; init; } = string.Empty;
    }
}
