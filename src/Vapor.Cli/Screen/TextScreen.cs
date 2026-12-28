using Spectre.Console;
using Vapor.Cli.Commands;
using Vapor.Core.Catalog;
using Vapor.Core.Safety;

namespace Vapor.Cli.Screen;

internal sealed class TextScreen(IAnsiConsole console)
{
    private bool Narrow => console.Profile.Width < 64;
    private void Line(string value = "")
    {
        var text = SafeText.Display(value);
        if (text.Length > console.Profile.Width && text.TrimStart().Length > console.Profile.Width)
            text = text.TrimStart();
        console.Write(new Text(text + Environment.NewLine));
    }

    internal void Write(Result result)
    {
        var color = console.Profile.Capabilities.ColorSystem == ColorSystem.Standard ? Color.Red : new Color(214, 60, 82);
        console.Write(new Text(Narrow ? "# " : "■ ", new Style(color)));
        if (result.Command == "info")
        {
            Info(result.Items[0]);
            return;
        }
        Line(result.Command == "search" ? "vapor  Search results" : "vapor  Vaporsoft products");
        foreach (var group in result.Items.GroupBy(item => item.Product.Kind))
        {
            Line();
            Line("  " + Heading(group.Key));
            foreach (var item in group) Row(item);
        }
        Line();
        Line(Narrow ? "  info | search | help" : "  info · search · help");
    }

    private static string Heading(Kind kind) => kind switch
    {
        Kind.App => "apps",
        Kind.Library => "libraries",
        Kind.Theme => "themes",
        Kind.Web => "web apps",
        _ => throw new InvalidOperationException("Unknown kind."),
    };

    private void Row(Item item)
    {
        var id = item.Product.Id.ToString();
        var version = item.Newest?.ToString() ?? "";
        var detail = Labels.Detail(item);
        if (Narrow || id.Length > 15 || version.Length > 14 || detail.Length + 33 > console.Profile.Width)
        {
            Line($"  {id} {version}".TrimEnd());
            Line("    " + detail);
        }
        else Line($"  {id,-16}{version,-15}{detail}");
    }

    private void Info(Item item)
    {
        var p = item.Product;
        Line($"vapor  {p.Name} ({item.Source}/{p.Id})");
        Line("  " + p.Summary);
        Line($"  {p.Publisher} {(Narrow ? "|" : "·")} {p.License}");
        foreach (var link in new[] { p.Homepage, p.Repo, p.Url }.OfType<string>()) Line("  " + link);
        if (p.Pwa is { } pwa) Line("  Manifest " + pwa.Manifest);
        if (p.Kind == Kind.Web) return;
        Line();
        Line("  " + (item.Newest is { } newest ? $"Newest for this computer: {newest}" : Labels.Platforms(p)));
        if (Labels.UsesFallback(item))
            Line("  Using win-x64 on Windows Arm.");
        foreach (var release in item.Versions)
        {
            Line();
            Line("  " + release.Version);
            Details(release);
        }
        foreach (var (version, reason) in p.Pulled) Line($"  {version} pulled: {reason}");
    }

    private void Details(Release release)
    {
        switch (release)
        {
            case AppRelease app:
                Downloads(app.Downloads);
                foreach (var (name, path) in app.Commands) Line($"    Command {name} -> {path}");
                foreach (var (name, path) in app.Shortcuts) Line($"    Shortcut {name} -> {path}");
                foreach (var folder in app.Keep) Line($"    Keeps {folder}");
                break;
            case ThemeRelease theme:
                Downloads(theme.Downloads);
                break;
            case LibraryRelease library:
                foreach (var package in library.Packages)
                    Line($"    {package.Registry} {package.Name} {package.Label}".TrimEnd());
                break;
        }
    }

    private void Downloads(IReadOnlyDictionary<string, Download> downloads)
    {
        foreach (var (target, download) in downloads)
        {
            Line(FormattableString.Invariant($"    {target}  {download.Size} bytes"));
            Line("    " + download.Url);
            Line("    SHA-256 " + download.Hash);
            if (download.Folder is { } folder) Line("    Folder " + folder);
        }
    }
}
