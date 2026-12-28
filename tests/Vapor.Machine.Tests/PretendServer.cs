using System.Net;
using System.Net.Http.Headers;

namespace Vapor.Machine.Tests;

/// <summary>Gives the answers that a test lined up, in that order, and keeps what it was asked for.</summary>
internal sealed class PretendServer(byte[] file) : HttpMessageHandler
{
    private const string One = "\"one\"";

    private readonly Queue<Func<HttpResponseMessage>> _replies = new();

    internal List<string> Asked { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Asked.Add($"{request.RequestUri} {request.Headers.Range}".Trim());
        return Task.FromResult(_replies.Dequeue()());
    }

    internal void Whole(string? tag = One) => Bytes(file, tag);

    internal void Bytes(byte[] bytes, string? tag = One) => Reply(HttpStatusCode.OK, new ByteArrayContent(bytes), tag);

    internal void Rest(int start, string tag = One)
    {
        var rest = new ByteArrayContent(file[start..]);
        rest.Headers.ContentRange = new(start, file.Length - 1, file.Length);
        Reply(HttpStatusCode.PartialContent, rest, tag);
    }

    /// <summary>Gives the start of the file, and then breaks off or says nothing more.</summary>
    internal void Break(int after, bool silent = false, string? tag = One) =>
        Reply(HttpStatusCode.OK, new StreamContent(new BadLine(file[..after], silent)), tag);

    internal void Endless() => Reply(HttpStatusCode.OK, new StreamContent(new EndlessLine()), One);

    internal void Status(int status, TimeSpan? wait = null) => _replies.Enqueue(() =>
    {
        var reply = new HttpResponseMessage((HttpStatusCode)status);
        if (wait is { } time) reply.Headers.RetryAfter = new(time);
        return reply;
    });

    internal void SendOn(string address) => _replies.Enqueue(() =>
    {
        var reply = new HttpResponseMessage(HttpStatusCode.Found);
        reply.Headers.Location = new(address);
        return reply;
    });

    internal void NoNetwork() => _replies.Enqueue(() => throw new HttpRequestException("No network."));

    private void Reply(HttpStatusCode status, HttpContent content, string? tag) => _replies.Enqueue(() =>
    {
        var reply = new HttpResponseMessage(status) { Content = content };
        if (tag is not null) reply.Headers.ETag = EntityTagHeaderValue.Parse(tag);
        return reply;
    });

    private sealed class BadLine(byte[] bytes, bool silent) : MemoryStream(bytes)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (Position < Length) return await base.ReadAsync(buffer, cancellationToken);
            if (silent) await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new IOException("The connection was closed.");
        }
    }

    private sealed class EndlessLine : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(buffer.Length);
    }
}

/// <summary>Waits take no time here. It keeps how long they would have been.</summary>
internal sealed class NoWaiting : TimeProvider
{
    internal List<TimeSpan> Waits { get; } = [];

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (dueTime > TimeSpan.Zero) Waits.Add(dueTime);
        return base.CreateTimer(callback, state, dueTime > TimeSpan.Zero ? TimeSpan.Zero : dueTime, period);
    }
}
