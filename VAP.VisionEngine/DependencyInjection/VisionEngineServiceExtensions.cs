using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Interfaces;

namespace VAP.VisionEngine.DependencyInjection;

public static class VisionEngineServiceExtensions
{
    /// <summary>注册视觉引擎服务</summary>
    public static IServiceCollection AddVapVisionEngine(this IServiceCollection services)
    {
        // 引擎列表（后续可动态注册多引擎）
        services.AddSingleton<IEnumerable<IVisionEngine>>(sp => sp.GetServices<IVisionEngine>());

        // 引擎运行时管理器
        services.AddSingleton<EngineRuntimeManager>();

        return services;
    }
}
