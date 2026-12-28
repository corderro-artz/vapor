using Polly;
using Polly.Retry;
using Vapor.Core;

namespace Vapor.Machine.Downloads;

/// <summary>Something that can be over in a moment.</summary>
internal sealed class PassingException(TimeSpan? wait, Exception? cause = null) : Exception("It may work in a moment.", cause)
{
    /// <summary>How long the server asks to wait.</summary>
    internal TimeSpan? Wait { get; } = wait < TimeSpan.Zero ? null : wait;
}

/// <summary>Tries again up to three times, each time after a longer wait, but only for what can pass.</summary>
internal static class Retries
{
    private static readonly TimeSpan s_longestWait = TimeSpan.FromMinutes(1);

    internal static async Task RunAsync(Func<CancellationToken, Task> attempt, TimeProvider clock, CancellationToken stop)
    {
        var retry = new ResiliencePipelineBuilder { TimeProvider = clock }.AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder().Handle<PassingException>(error => error.Wait is null || error.Wait <= s_longestWait),
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            DelayGenerator = static next => ValueTask.FromResult((next.Outcome.Exception as PassingException)?.Wait),
        }).Build();
        try
        {
            await retry.ExecuteAsync(async token => await attempt(token).ConfigureAwait(false), stop).ConfigureAwait(false);
        }
        catch (PassingException error)
        {
            throw new ProblemException(Problem.Unreachable, error);
        }
    }
}
