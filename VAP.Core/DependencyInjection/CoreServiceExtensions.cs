using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Messaging;
using VAP.Core.Solution;

namespace VAP.Core.DependencyInjection;

public static class CoreServiceExtensions
{
    /// <summary>注册 VAP.Core 核心服务（消息总线 + 解决方案管理器）</summary>
    public static IServiceCollection AddVapCore(this IServiceCollection services)
    {
        services.AddSingleton<IMessageBus>(MessageBus.Default);
        services.AddSingleton<SolutionManager>();
        services.AddSingleton<RecentProjectsManager>();
        return services;
    }
}
