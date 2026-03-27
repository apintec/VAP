namespace VAP.Core.Solution.Models;

/// <summary>通讯设备配置</summary>
public sealed class CommunicationConfig
{
    public string Id   { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = string.Empty;

    /// <summary>通讯类型：TcpClient / TcpServer / Serial / IO</summary>
    public string Type { get; set; } = "TcpClient";

    public string Host { get; set; } = "127.0.0.1";
    public int    Port { get; set; } = 5000;

    /// <summary>是否在启动时自动连接</summary>
    public bool AutoConnect { get; set; } = false;

    /// <summary>扩展参数（串口波特率等）</summary>
    public Dictionary<string, object?> Params { get; set; } = new();
}
