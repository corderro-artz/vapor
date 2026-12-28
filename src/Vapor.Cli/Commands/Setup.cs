using Vapor.Cli.Screen;
using Vapor.Core;
using Vapor.Machine;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Commands;

internal sealed record SetupOptions(bool Check, bool NoPath, bool AllowClash, string? Sha256);

/// <summary>Puts things as the records say they should be. It never asks anything.</summary>
internal sealed class Setup(Session session, SetupOptions options, SetupScreen screen)
{
    internal async Task<int> RunAsync(CancellationToken stop)
    {
        var answer = await AnswerAsync(stop).ConfigureAwait(false);
        screen.Show(answer, options.Check, session);
        return answer switch
        {
            Problem problem => (int)problem.Exit,
            SetupReport report => (int)(options.Check && report.Steps.Count != 0 ? ExitCode.Failed : ExitCode.Done),
        };
    }

    private async Task<Answer<SetupReport>> AnswerAsync(CancellationToken stop)
    {
        switch (Myself.Find(options.Sha256))
        {
            case Self self:
                return await DoAsync(new(self, !options.NoPath, options.AllowClash), stop).ConfigureAwait(false);
            case Problem problem:
                return problem;
            default:
                return Problem.Bug;
        }
    }

    private async Task<Answer<SetupReport>> DoAsync(SetupRequest request, CancellationToken stop)
    {
        try
        {
            var setup = session.Setup();
            return options.Check ? setup.Look(request) : await setup.RunAsync(request, stop).ConfigureAwait(false);
        }
        catch (ProblemException error)
        {
            session.Log.Add(error);
            return error.Problem;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            return Problem.Stopped;
        }
    }
}
