namespace VAP.Solution.Models;

public sealed class GlobalSettings
{
    public string SaveImagePath { get; set; } = "vgdata";
    public bool SaveImageEnabled { get; set; } = false;
    public string SaveImageMode { get; set; } = "NgOnly";
    public string Language { get; set; } = "zh-CN";
    public int DataRetentionDays { get; set; } = 30;
    public bool ShowResultImage { get; set; } = true;
    public bool SaveResultEnabled { get; set; } = true;
    public string ResultSavePath { get; set; } = "vgdata/results";
}
