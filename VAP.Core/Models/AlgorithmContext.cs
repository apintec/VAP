namespace VAP.Core.Models;

/// <summary>算法执行上下文</summary>
public class AlgorithmContext
{
    public byte[]? ImageData { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
}
