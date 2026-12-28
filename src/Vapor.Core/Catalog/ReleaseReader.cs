namespace Vapor.Core.Catalog;

internal static class ReleaseReader
{
    internal static Answer<Release> Read(string kind, string path, byte[] bytes, List<Notice> notices)
    {
        if (kind == "web") return Problem.WebVersion;
        var number = path[(path.LastIndexOf('/') + 1)..^5];
        return kind switch
        {
            "app" => CatalogReader.ReadFile(bytes, CatalogJson.Default.AppFile) switch
            {
                AppFile app => Releases.App(app, number),
                Problem failure => failure,
            },
            "library" => CatalogReader.ReadFile(bytes, CatalogJson.Default.LibraryFile) switch
            {
                LibraryFile library => Releases.Library(library, number),
                Problem failure => failure,
            },
            "theme" => CatalogReader.ReadFile(bytes, CatalogJson.Default.ThemeFile) switch
            {
                ThemeFile theme => Releases.Theme(theme, number, path, notices),
                Problem failure => failure,
            },
            _ => Problem.InvalidProduct,
        };
    }
}
