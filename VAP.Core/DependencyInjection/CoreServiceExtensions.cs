using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Messaging;

namespace VAP.Core.DependencyInjection;

public static class CoreServiceExtensions
{
    /// <summary>注册 VAP.Core 核心服务（消息总线）</summary>
    public static IServiceCollection AddVapCore(this IServiceCollection services)
    {
        // 消息总线：全局单例，复用 MessageBus.Default
        services.AddSingleton<IMessageBus>(MessageBus.Default);
        return services;
    }
}
