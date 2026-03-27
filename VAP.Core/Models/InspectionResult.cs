namespace VAP.Core.Models;

/// <summary>单次检测结果（一个画面的完整结果）</summary>
public class InspectionResult
{
    /// <summary>全局自增序列号（同一会话内唯一）</summary>
    public int      Sn        { get; set; }
    public string   EngineId  { get; set; } = string.Empty;
    public string   ViewId    { get; set; } = string.Empty;
    public string   ViewName  { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool     IsOk      { get; set; }
    /// <summary>算法链总执行耗时（毫秒）</summary>
    public double   ElapsedMs { get; set; }
    public List<AlgorithmResult> AlgorithmResults { get; set; } = new();

    /// <summary>主要缺陷分类（第一个判 NG 的算法的 DefectType；OK 时为 null）</summary>
    public string? DefectClass
        => AlgorithmResults.FirstOrDefault(r => !r.IsOk)?.DefectType;

    /// <summary>综合评分（所有算法评分的平均值）</summary>
    public double AverageScore
        => AlgorithmResults.Count == 0 ? 1.0
         : AlgorithmResults.Average(r => r.Score);
}
