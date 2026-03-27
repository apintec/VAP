using Microsoft.Extensions.DependencyInjection;
using VAP.Algorithm.Algorithms;

namespace VAP.Algorithm.DependencyInjection;

public static class AlgorithmServiceExtensions
{
    /// <summary>注册算法工厂（单例）</summary>
    public static IServiceCollection AddVapAlgorithm(this IServiceCollection services)
    {
        services.AddSingleton<AlgorithmFactory>();
        return services;
    }

    /// <summary>
    /// 向工厂注册所有内置算法。
    /// 在 DI 容器构建完成后调用（e.g. AppHost.Build() 末尾）。
    /// </summary>
    public static void RegisterDefaults(AlgorithmFactory factory)
    {
        factory.Register("pass_through", () => new PassThroughAlgorithm());
        factory.Register("threshold",    () => new ThresholdAlgorithm());
    }
}
