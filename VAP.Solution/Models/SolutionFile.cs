namespace VAP.Solution.Models;

public sealed class SolutionFile
{
    public string Version { get; set; } = "1.0";
    public string Name { get; set; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public string? FilePath { get; set; }

    public DateTime LastModified { get; set; } = DateTime.Now;
    public List<EngineConfig> Engines { get; set; } = new();
    public GlobalSettings GlobalSettings { get; set; } = new();
}
