using VAP.Core.Interfaces;
using VAP.Core.Models;

namespace VAP.Algorithm.Algorithms;

/// <summary>
/// 透传算法 — 始终返回 OK，可作为算法链的占位符或冒烟测试使用。
/// 注册 ID: <c>pass_through</c>
/// </summary>
public sealed class PassThroughAlgorithm : IAlgorithm
{
    public string Name => "透传（始终OK）";

    public void Initialize(Dictionary<string, object> parameters)
    {
        // 无需初始化
    }

    public AlgorithmResult Execute(AlgorithmContext context)
        => new()
        {
            IsOk  = true,
            Score = 1.0,
            Data  = { ["info"] = "pass_through: no check performed" }
        };

    public void Dispose()
    {
        // 无需释放
    }
}
