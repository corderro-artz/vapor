using System.Net;
using Vapor.Core;
using Vapor.Machine.Sources;

namespace Vapor.Machine.Downloads;

internal sealed record Job(Uri Address, long Size, Part Part, IProgress<long>? Progress);

/// <summary>One try at a download, which goes on from what is already here.</summary>
internal sealed class Attempt(HttpClient http, TimeProvider clock, TimeSpan quiet, Job job)
{
    internal async Task RunAsync(CancellationToken stop)
    {
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(stop);
        try
        {
            using var response = await AskAsync(silence).ConfigureAwait(false);
            await ReadAsync(response, silence).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            throw new PassingException(null, error);
        }
        catch (InvalidDataException error)
        {
            throw new ProblemException(Problem.UnsafeAddress, error);
        }
    }

    /// <summary>Asks for the rest, or for the whole file if the server now has another one.</summary>
    private async Task<HttpResponseMessage> AskAsync(CancellationTokenSource silence)
    {
        var start = job.Part.Tag is null ? 0 : job.Part.Length;
        var response = await SendAsync(start, silence).ConfigureAwait(false);
        if (start == 0 || job.Part.IsRest(response, start)) return response;
        if (response.StatusCode is HttpStatusCode.OK)
        {
            job.Part.Delete();
            return response;
        }
        if (response.StatusCode is not (HttpStatusCode.PartialContent or HttpStatusCode.RequestedRangeNotSatisfiable)) return response;
        response.Dispose();
        job.Part.Delete();
        return await SendAsync(0, silence).ConfigureAwait(false);
    }

    private Task<HttpResponseMessage> SendAsync(long start, CancellationTokenSource silence)
    {
        silence.CancelAfter(quiet);
        return Transport.RequestAsync(http, job.Address, headers =>
        {
            if (start != 0) headers.Range = new(start, null);
        }, silence.Token);
    }

    private async Task ReadAsync(HttpResponseMessage response, CancellationTokenSource silence)
    {
        Replies.Check(response, clock);
        await using var file = job.Part.Open(response);
        var stream = await response.Content.ReadAsStreamAsync(silence.Token).ConfigureAwait(false);
        await using var _ = stream.ConfigureAwait(false);
        var buffer = new byte[81920];
        while (await NextAsync(stream, buffer, silence).ConfigureAwait(false) is var count and not 0)
        {
            if (file.Length + count > job.Size) throw Wrong(file);
            await file.WriteAsync(buffer.AsMemory(0, count), silence.Token).ConfigureAwait(false);
            job.Progress?.Report(file.Length);
        }
        if (file.Length != job.Size) throw Wrong(file);
    }

    private ProblemException Wrong(FileStream file)
    {
        file.Dispose();
        job.Part.Delete();
        return new(Problem.WrongSize);
    }

    // Only a failed read can pass. A failed write is a disk that is full, and trying again won't help.
    private async Task<int> NextAsync(Stream stream, byte[] buffer, CancellationTokenSource silence)
    {
        silence.CancelAfter(quiet);
        try
        {
            return await stream.ReadAsync(buffer, silence.Token).ConfigureAwait(false);
        }
        catch (IOException error)
        {
            throw new PassingException(null, error);
        }
    }
}
