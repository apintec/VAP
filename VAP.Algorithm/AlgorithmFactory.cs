using VAP.Core.Interfaces;

namespace VAP.Algorithm;

/// <summary>算法工厂 - 注册和创建算法实例</summary>
public class AlgorithmFactory
{
    private readonly Dictionary<string, Func<IAlgorithm>> _registry = new();

    public IEnumerable<string> AvailableAlgorithms => _registry.Keys;

    public void Register(string name, Func<IAlgorithm> factory)
        => _registry[name] = factory;

    public IAlgorithm? Create(string name)
        => _registry.TryGetValue(name, out var factory) ? factory() : null;
}
