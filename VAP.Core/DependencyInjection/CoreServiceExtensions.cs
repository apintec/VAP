using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Camera;
using VAP.Core.Config;
using VAP.Core.Messaging;
using VAP.Core.Services;
using VAP.Core.Solution;

namespace VAP.Core.DependencyInjection;

public static class CoreServiceExtensions
{
    /// <summary>注册 VAP.Core 核心服务</summary>
    public static IServiceCollection AddVapCore(this IServiceCollection services)
    {
        services.AddSingleton<IMessageBus>(MessageBus.Default);
        services.AddSingleton<SolutionManager>();
        services.AddSingleton<RecentProjectsManager>();
        services.AddSingleton<AppSettingsManager>();
        services.AddSingleton<CameraManager>();
        services.AddSingleton<InspectionDataRecorder>();
        return services;
    }
}
