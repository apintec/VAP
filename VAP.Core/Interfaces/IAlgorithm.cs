using VAP.Core.Models;

namespace VAP.Core.Interfaces;

/// <summary>算法接口</summary>
public interface IAlgorithm
{
    string Name { get; }
    AlgorithmResult Execute(AlgorithmContext context);
}
