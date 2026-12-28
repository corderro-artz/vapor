using System.Net;
using Vapor.Core;

namespace Vapor.Machine.Downloads;

/// <summary>What a server's answer means: a file, a busy moment, or no.</summary>
internal static class Replies
{
    internal static void Check(HttpResponseMessage response, TimeProvider clock)
    {
        if (response.StatusCode is HttpStatusCode.OK or HttpStatusCode.PartialContent) return;
        if ((int)response.StatusCode is not (408 or 429 or 500 or 502 or 503 or 504))
            throw new ProblemException(Problem.DownloadMissing with { Detail = $"The server answered {(int)response.StatusCode}." });
        var after = response.Headers.RetryAfter;
        throw new PassingException(after?.Delta ?? after?.Date - clock.GetUtcNow());
    }
}
