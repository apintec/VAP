using Microsoft.Extensions.DependencyInjection;

namespace VAP.Algorithm.DependencyInjection;

public static class AlgorithmServiceExtensions
{
    /// <summary>注册算法工厂（单例）</summary>
    public static IServiceCollection AddVapAlgorithm(this IServiceCollection services)
    {
        services.AddSingleton<AlgorithmFactory>();
        return services;
    }
}
