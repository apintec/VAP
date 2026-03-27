namespace VAP.Core.Solution;

/// <summary>解决方案操作相关异常</summary>
public sealed class SolutionException : Exception
{
    public SolutionException(string message) : base(message) { }
    public SolutionException(string message, Exception inner) : base(message, inner) { }
}
