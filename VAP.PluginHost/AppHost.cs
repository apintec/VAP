using Microsoft.Extensions.DependencyInjection;
using VAP.Algorithm;
using VAP.Algorithm.DependencyInjection;
using VAP.Core.Interfaces;
using VAP.Core.Messaging;
using VAP.Solution;

namespace VAP.PluginHost;

public static class AppHost
{
    private static IServiceProvider? _services;

    public static IServiceProvider Services
        => _services ?? throw new InvalidOperationException("AppHost not initialized.");

    public static IServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton<IMessageBus>(MessageBus.Default);
        services.AddVapAlgorithm();
        services.AddSingleton<SolutionManager>();
        services.AddSingleton<RecentProjectsManager>();
        services.AddSingleton<PluginLoader>();

        configure?.Invoke(services);

        _services = services.BuildServiceProvider();

        AlgorithmServiceExtensions.RegisterDefaults(_services.GetRequiredService<AlgorithmFactory>());

        var loader = _services.GetRequiredService<PluginLoader>();
        var pluginDir = Path.Combine(AppContext.BaseDirectory, "Plugins");
        loader.LoadFromDirectory(pluginDir);
        loader.InitializeAll();

        var algoFactory = _services.GetRequiredService<AlgorithmFactory>();
        foreach (var plugin in loader.GetAllAlgorithmPlugins())
        {
            algoFactory.RegisterFromPlugin(plugin);
        }

        Console.WriteLine($"[AppHost] Loaded {algoFactory.Count} algorithms");

        return _services;
    }

    public static T Get<T>() where T : notnull
        => Services.GetRequiredService<T>();

    public static void Shutdown()
    {
        if (_services is null) return;
        try { Get<PluginLoader>().ShutdownAll(); } catch { }
        (_services as IDisposable)?.Dispose();
        _services = null;
    }
}
