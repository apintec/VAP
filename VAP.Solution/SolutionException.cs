namespace VAP.Solution;

public sealed class SolutionException : Exception
{
    public SolutionException(string message) : base(message) { }
    public SolutionException(string message, Exception inner) : base(message, inner) { }
}
