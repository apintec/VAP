using System.Reflection;
using VAP.Core.Interfaces;

namespace VAP.PluginHost;

/// <summary>
/// 插件加载器 - 从程序集目录动态加载插件。
/// <para>支持两类插件：</para>
/// <list type="bullet">
///   <item><see cref="ICameraPlugin"/> — 相机插件（VAP.Plugin.Camera.*.dll）</item>
///   <item><see cref="IAlgorithmPlugin"/> — 算法插件（VAP.Algorithm.*.dll）</item>
/// </list>
/// </summary>
public class PluginLoader
{
    private readonly Dictionary<string, IPlugin> _plugins = new();
    private readonly Dictionary<string, IAlgorithmPlugin> _algorithmPlugins = new();

    /// <summary>所有已加载的插件</summary>
    public IReadOnlyDictionary<string, IPlugin> Plugins => _plugins;

    /// <summary>已加载的算法插件</summary>
    public IReadOnlyDictionary<string, IAlgorithmPlugin> AlgorithmPlugins => _algorithmPlugins;

    /// <summary>
    /// 扫描目录，加载所有插件 DLL。
    /// <para>匹配规则：VAP.Plugin.*.dll（相机等）和 VAP.Algorithm.*.dll（算法）</para>
/// </summary>
    public void LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory)) return;

        // 加载所有 VAP.Plugin.*.dll 和 VAP.Algorithm.*.dll
        var patterns = new[] { "VAP.Plugin.*.dll", "VAP.Algorithm.*.dll" };
        foreach (var pattern in patterns)
        {
            foreach (var dll in Directory.GetFiles(directory, pattern))
            {
                LoadAssembly(dll);
            }
        }
    }

    /// <summary>加载单个程序集中的所有插件</summary>
    private void LoadAssembly(string dll)
    {
        try
        {
            var assembly = Assembly.LoadFrom(dll);
            foreach (var type in assembly.GetExportedTypes()
                .Where(t => !t.IsAbstract && typeof(IPlugin).IsAssignableFrom(t)))
            {
                if (Activator.CreateInstance(type) is IPlugin plugin)
                {
                    _plugins[plugin.Id] = plugin;

                    // 如果是算法插件，额外注册到算法插件字典
                    if (plugin is IAlgorithmPlugin algoPlugin)
                    {
                        _algorithmPlugins[plugin.Id] = algoPlugin;
                        Console.WriteLine($"[PluginLoader] 算法插件已加载: {plugin.Name} ({plugin.Id})");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PluginLoader] 加载失败: {dll} -> {ex.Message}");
        }
    }

    /// <summary>初始化所有已加载的插件</summary>
    public void InitializeAll()
    {
        foreach (var p in _plugins.Values) p.Initialize();
    }

    /// <summary>关闭并释放所有已加载的插件</summary>
    public void ShutdownAll()
    {
        foreach (var p in _plugins.Values) p.Shutdown();
    }

    /// <summary>根据 ID 获取指定类型的插件</summary>
    public T? GetPlugin<T>(string id) where T : class, IPlugin
        => _plugins.TryGetValue(id, out var p) ? p as T : null;

    /// <summary>获取所有已加载的算法插件</summary>
    public IEnumerable<IAlgorithmPlugin> GetAllAlgorithmPlugins()
        => _algorithmPlugins.Values;
}
