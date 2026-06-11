using VAP.Core.Interfaces;

namespace VAP.Algorithm;

/// <summary>
/// 算法工厂 - 注册、管理和创建算法实例。
/// <para>支持两种注册方式：</para>
/// <list type="bullet">
///   <item><see cref="Register"/> — 手动注册内置算法</item>
///   <item><see cref="RegisterFromPlugin"/> — 从算法插件自动注册</item>
/// </list>
/// </summary>
public class AlgorithmFactory
{
    private readonly Dictionary<string, Func<IAlgorithm>> _registry = new();
    private readonly Dictionary<string, AlgorithmInfo> _metadata = new();

    /// <summary>所有已注册的算法 ID</summary>
    public IEnumerable<string> AvailableAlgorithms => _registry.Keys;

    /// <summary>已注册的算法总数</summary>
    public int Count => _registry.Count;

    /// <summary>
    /// 手动注册算法（用于内置算法）。
    /// <param name="algorithmId">算法唯一标识</param>
    /// <param name="factory">工厂方法，每次调用创建新实例</param>
    /// <param name="name">算法显示名称</param>
    /// </summary>
    public void Register(string algorithmId, Func<IAlgorithm> factory, string? name = null)
    {
        _registry[algorithmId] = factory;

        // 如果没有提供元数据，创建默认元数据
        if (!_metadata.ContainsKey(algorithmId))
        {
            _metadata[algorithmId] = new AlgorithmInfo
            {
                Id = algorithmId,
                Name = name ?? algorithmId,
                Description = string.Empty
            };
        }
    }

    /// <summary>
    /// 从算法插件注册所有算法。
    /// <param name="plugin">算法插件实例</param>
    /// </summary>
    public void RegisterFromPlugin(IAlgorithmPlugin plugin)
    {
        foreach (var info in plugin.Algorithms)
        {
            _registry[info.Id] = () => plugin.CreateAlgorithm(info.Id)
                ?? throw new InvalidOperationException($"插件 {plugin.Id} 无法创建算法: {info.Id}");
            _metadata[info.Id] = info;
            Console.WriteLine($"[AlgorithmFactory] 插件算法已注册: {info.Name} ({info.Id})");
        }
    }

    /// <summary>创建算法实例</summary>
    public IAlgorithm? Create(string algorithmId)
        => _registry.TryGetValue(algorithmId, out var factory) ? factory() : null;

    /// <summary>获取算法元数据（用于 UI 参数面板渲染）</summary>
    public AlgorithmInfo? GetMetadata(string algorithmId)
        => _metadata.TryGetValue(algorithmId, out var info) ? info : null;

    /// <summary>获取所有已注册算法的元数据</summary>
    public IReadOnlyDictionary<string, AlgorithmInfo> GetAllMetadata()
        => _metadata;

    /// <summary>检查算法是否已注册</summary>
    public bool Contains(string algorithmId)
        => _registry.ContainsKey(algorithmId);
}
