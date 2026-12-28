using System.Text.RegularExpressions;
using Vapor.Core.Safety;

namespace Vapor.Core.Catalog;

internal static partial class Checks
{
    [GeneratedRegex(@"^https://[a-z0-9-]+(\.[a-z0-9-]+)+(/[!-\[\]-~]*)?\z")]
    private static partial Regex Address { get; }

    internal static bool Link(string? url) => url is null ||
        (url.Length <= 500 && Address.IsMatch(url) && Uri.TryCreate(url, UriKind.Absolute, out _));

    internal static bool Header(HeaderFile file) =>
        ProductId.Parse(file.Name) is not null && SafeText.Valid(file.Title, 60) && Link(file.Homepage);

    internal static Kind KindOf(string kind) => kind switch
    {
        "app" => Kind.App,
        "library" => Kind.Library,
        "theme" => Kind.Theme,
        "web" => Kind.Web,
        _ => throw new InvalidOperationException("Unknown kind."),
    };

    internal static bool About(AboutFile file, string folder) =>
        file.Id == folder && ProductId.Parse(file.Id) is not null && !SafePath.IsDevice(file.Id)
        && SafeText.Valid(file.Name, 60) && SafeText.Valid(file.Summary, 100)
        && SafeText.Valid(file.Publisher, 60) && SafeText.Valid(file.License, 100)
        && Link(file.Repo) && Link(file.Homepage) && ValidKind(file);

    private static bool ValidKind(AboutFile file) => file.Kind switch
    {
        "web" => file.Pulled is null && file.Url is not null && Link(file.Url) && ValidSite(file.Url, file.Pwa),
        "app" or "theme" or "library" => file.Url is null && file.Pwa is null && file.Pulled is not { Count: 0 },
        _ => false,
    };

    private static bool ValidSite(string url, WebApp? app)
    {
        if (app is null) return true;
        if (!Link(app.Manifest) || !Link(app.Id)) return false;
        var origin = new Uri(url).GetLeftPart(UriPartial.Authority);
        var id = new Uri(app.Id);
        return new Uri(app.Manifest).GetLeftPart(UriPartial.Authority) == origin
            && id.GetLeftPart(UriPartial.Authority) == origin && id.AbsoluteUri == app.Id
            && !app.Id.Contains('#', StringComparison.Ordinal);
    }

    internal static bool Reason(string value) => SafeText.Valid(value, 200);
}
