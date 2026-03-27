using VAP.Core.Interfaces;

namespace VAP.Plugin.IO;

/// <summary>模拟 IO 插件（开发/测试用）</summary>
public class SimulatedIOPlugin : IPlugin
{
    public string Id => "io.simulated";
    public string Name => "模拟IO";
    public string Version => "1.0.0";

    private readonly bool[] _inputs = new bool[16];
    private readonly bool[] _outputs = new bool[16];

    public void Initialize() { }
    public void Shutdown() { }

    public bool ReadInput(int channel) => _inputs[channel];
    public void WriteOutput(int channel, bool value) => _outputs[channel] = value;
}
