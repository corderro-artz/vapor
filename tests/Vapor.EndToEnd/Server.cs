using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Vapor.EndToEnd;

/// <summary>
/// Gives a shop's catalog and files over https. Its certificate is made for the run, and only a machine that trusts it
/// can do these tests. VAPOR_TEST_CERTIFICATE names it; without that they are skipped.
/// </summary>
internal sealed class Server : IAsyncDisposable
{
    private readonly WebApplication _app;

    private Server(WebApplication app) => _app = app;

    internal required Answers Answers { get; init; }

    internal static async Task<Server> OpenAsync(Shop shop)
    {
        var path = Environment.GetEnvironmentVariable("VAPOR_TEST_CERTIFICATE");
        Assert.SkipWhen(string.IsNullOrEmpty(path), "Only CI trusts the certificate of this server.");
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(path!, "vapor");
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        // macOS lets a normal account have port 443 only for all addresses at once.
        builder.WebHost.UseKestrelHttpsConfiguration().ConfigureKestrel(kestrel =>
            kestrel.Listen(OperatingSystem.IsMacOS() ? IPAddress.Any : IPAddress.Loopback, 443, listen => listen.UseHttps(certificate)));
        var server = new Server(builder.Build()) { Answers = new(shop) };
        server._app.Run(server.Answers.AnswerAsync);
        await server._app.StartAsync(TestContext.Current.CancellationToken);
        return server;
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
