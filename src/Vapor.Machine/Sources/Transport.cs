using System.Net.Http.Headers;

namespace Vapor.Machine.Sources;

internal static class Transport
{
    private const int MaxHops = 10;

    internal static bool Allowed(Uri uri) => uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0;

    internal static async Task<HttpResponseMessage> RequestAsync(HttpClient http, Uri address,
        Action<HttpRequestHeaders> prepare, CancellationToken stop)
    {
        for (var hop = 0; hop <= MaxHops; hop++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            prepare(request.Headers);
            var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop).ConfigureAwait(false);
            if ((int)response.StatusCode is not (301 or 302 or 303 or 307 or 308)) return response;
            using (response)
            {
                if (response.Headers.Location is not { } next || !Uri.TryCreate(address, next, out var uri) || !Allowed(uri))
                    throw new InvalidDataException();
                address = uri;
            }
        }
        throw new InvalidDataException();
    }

    internal static async Task<byte[]> DownloadAsync(HttpResponseMessage response, CancellationToken stop)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(stop).ConfigureAwait(false);
        using var bytes = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, stop).ConfigureAwait(false)) != 0)
        {
            if (bytes.Length + count > Archive.MaxBytes) throw new InvalidDataException();
            bytes.Write(buffer, 0, count);
        }
        return bytes.ToArray();
    }
}
