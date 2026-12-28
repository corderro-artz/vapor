using Vapor.Core;

namespace Vapor.Machine;

/// <summary>Something expected that went wrong deep inside. It is caught in one place, which shows the problem.</summary>
public sealed class ProblemException(Problem problem, Exception? cause = null) : Exception(problem.Message, cause)
{
    public Problem Problem { get; } = problem;
}
