namespace VAP.Solution.Models;

public sealed class ViewConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;
    public string? CameraId { get; set; }
    public string BarcodeCondition { get; set; } = "Timestamp";
    public InspectionParams InspectionParams { get; set; } = new();
    public List<AlgorithmEntry> AlgorithmChain { get; set; } = new();
}
