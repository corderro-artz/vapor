using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Vapor.EndToEnd;

/// <summary>What the server says to each request.</summary>
internal sealed class Answers(Shop shop)
{
    /// <summary>What it was asked for, with the bytes if not all of them.</summary>
    internal List<string> Asked { get; } = [];

    /// <summary>Stops in the middle of the first file, until the one who asked goes away.</summary>
    internal bool HangsOnce { get; set; }

    internal TaskCompletionSource Hanging { get; } = new();

    internal async Task AnswerAsync(HttpContext context)
    {
        var name = context.Request.Path.Value!.TrimStart('/');
        lock (Asked) Asked.Add($"{name} {context.Request.Headers.Range}".Trim());
        // GitHub sends every download on to another address as well.
        if (!name.StartsWith("files/", StringComparison.Ordinal))
        {
            context.Response.Redirect("/files/" + name);
            return;
        }
        name = name["files/".Length..];
        var bytes = name == "catalog.tar.gz" ? shop.CatalogArchive() : shop.Files.GetValueOrDefault(name);
        if (bytes is null)
        {
            context.Response.StatusCode = 404;
            return;
        }
        if (HangsOnce && name != "catalog.tar.gz") await HangAsync(context, bytes);
        else await Results.Bytes(bytes, entityTag: Tag(bytes), enableRangeProcessing: true).ExecuteAsync(context);
    }

    private async Task HangAsync(HttpContext context, byte[] bytes)
    {
        HangsOnce = false;
        context.Response.ContentLength = bytes.Length;
        context.Response.Headers.ETag = Tag(bytes).ToString();
        await context.Response.Body.WriteAsync(bytes.AsMemory(0, bytes.Length / 2));
        await context.Response.Body.FlushAsync();
        Hanging.SetResult();
        await Task.Delay(Timeout.Infinite, context.RequestAborted).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private static EntityTagHeaderValue Tag(byte[] bytes) => new($"\"{Shop.Hash(bytes)}\"");
}
