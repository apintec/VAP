using Microsoft.Extensions.DependencyInjection;
using VAP.Core.Interfaces;

namespace VAP.Communication.DependencyInjection;

public static class CommunicationServiceExtensions
{
    /// <summary>注册通讯服务</summary>
    public static IServiceCollection AddVapCommunication(this IServiceCollection services)
    {
        // 通讯实例按需注册（宿主可调用 AddTcpClient 覆盖）
        services.AddSingleton<IEnumerable<ICommunication>>(sp => sp.GetServices<ICommunication>());
        return services;
    }

    /// <summary>注册一个 TCP 客户端通讯实例</summary>
    public static IServiceCollection AddTcpClient(
        this IServiceCollection services, string host, int port)
    {
        services.AddSingleton<ICommunication>(_ => new TcpCommunication(host, port));
        return services;
    }
}
