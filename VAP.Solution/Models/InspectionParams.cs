namespace VAP.Solution.Models;

public sealed class InspectionParams
{
    public int ExposureUs { get; set; } = 10_000;
    public double GainDb { get; set; } = 0;
    public int TriggerFreqHz { get; set; } = 10;
    public string TriggerMode { get; set; } = "Software";
    public string PixelFormat { get; set; } = "Mono8";
    public string JudgmentMode { get; set; } = "AllPass";
    public double ScoreThreshold { get; set; } = 0.5;
    public string? JudgeCondition { get; set; }
}
