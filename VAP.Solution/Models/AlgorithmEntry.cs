namespace VAP.Solution.Models;

public sealed class AlgorithmEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string AlgorithmId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public Dictionary<string, object?> Params { get; set; } = new();
}
