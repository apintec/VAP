using System;

namespace VAP.Core.Interfaces
{
    /// <summary>通讯接口</summary>
    public interface ICommunication
    {
        string Name { get; }
        bool IsConnected { get; }
        bool Connect();
        void Disconnect();
        void Send(byte[] data);
        event EventHandler<byte[]> DataReceived;
    }
}
