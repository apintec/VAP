using System.Reflection;
using VAP.Core.Interfaces;

namespace VAP.PluginHost;

/// <summary>插件加载器 - 从程序集目录动态加载插件</summary>
public class PluginLoader
{
    private readonly Dictionary<string, IPlugin> _plugins = new();

    public IReadOnlyDictionary<string, IPlugin> Plugins => _plugins;

    /// <summary>扫描目录，加载所有匹配 VAP.Plugin.*.dll 的程序集</summary>
    public void LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory)) return;

        foreach (var dll in Directory.GetFiles(directory, "VAP.Plugin.*.dll"))
        {
            try
            {
                var assembly = Assembly.LoadFrom(dll);
                foreach (var type in assembly.GetExportedTypes()
                    .Where(t => !t.IsAbstract && typeof(IPlugin).IsAssignableFrom(t)))
                {
                    if (Activator.CreateInstance(type) is IPlugin plugin)
                        _plugins[plugin.Id] = plugin;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PluginLoader] 加载失败: {dll} -> {ex.Message}");
            }
        }
    }

    public void InitializeAll()
    {
        foreach (var p in _plugins.Values) p.Initialize();
    }

    public void ShutdownAll()
    {
        foreach (var p in _plugins.Values) p.Shutdown();
    }

    public T? GetPlugin<T>(string id) where T : class, IPlugin
        => _plugins.TryGetValue(id, out var p) ? p as T : null;
}
