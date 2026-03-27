namespace VAP.Core.Models;

/// <summary>单次检测结果（一个画面的完整结果）</summary>
public class InspectionResult
{
    public string   EngineId  { get; set; } = string.Empty;
    public string   ViewId    { get; set; } = string.Empty;
    public string   ViewName  { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool     IsOk      { get; set; }
    /// <summary>算法链总执行耗时（毫秒）</summary>
    public double   ElapsedMs { get; set; }
    public List<AlgorithmResult> AlgorithmResults { get; set; } = new();
}
