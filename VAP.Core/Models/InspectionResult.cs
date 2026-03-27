namespace VAP.Core.Models;

/// <summary>单次检测结果</summary>
public class InspectionResult
{
    public string EngineId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool IsOk { get; set; }
    public List<AlgorithmResult> AlgorithmResults { get; set; } = new();
}
