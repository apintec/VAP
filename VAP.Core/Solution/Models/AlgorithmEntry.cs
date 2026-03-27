namespace VAP.Core.Solution.Models;

/// <summary>算法链中的一个算法节点</summary>
public sealed class AlgorithmEntry
{
    public string Id          { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>算法工厂中注册的算法名称</summary>
    public string AlgorithmId { get; set; } = string.Empty;

    public string Name    { get; set; } = string.Empty;
    public bool   Enabled { get; set; } = true;

    /// <summary>算法自定义参数键值对</summary>
    public Dictionary<string, object?> Params { get; set; } = new();
}
