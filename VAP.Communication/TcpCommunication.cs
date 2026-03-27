using System.Net.Sockets;
using VAP.Core.Interfaces;

namespace VAP.Communication;

/// <summary>TCP 客户端通讯实现</summary>
public class TcpCommunication : ICommunication
{
    private TcpClient? _client;
    private readonly string _host;
    private readonly int _port;

    public string Name => $"TCP:{_host}:{_port}";
    public bool IsConnected => _client?.Connected ?? false;

    public event EventHandler<byte[]>? DataReceived;

    public TcpCommunication(string host, int port)
    {
        _host = host;
        _port = port;
    }

    public bool Connect()
    {
        try { _client = new TcpClient(_host, _port); return true; }
        catch { return false; }
    }

    public void Disconnect()
    {
        _client?.Close();
        _client = null;
    }

    public void Send(byte[] data)
        => _client?.GetStream().Write(data, 0, data.Length);
}
