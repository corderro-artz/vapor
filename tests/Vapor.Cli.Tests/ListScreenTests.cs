using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core.Catalog;
using Vapor.Core.Versions;

namespace Vapor.Cli.Tests;

public sealed class ListScreenTests
{
    [Theory]
    [InlineData(false, 100)]
    [InlineData(true, 100)]
    [InlineData(false, 40)]
    public Task Installed(bool color, int width)
    {
        var version = SemVersion.Parse("1.0.0");
        var newer = SemVersion.Parse("1.1.0");
        Row[] rows =
        [
            new("vaporsoft/nfty", Kind.App, version),
            new("vaporsoft/crispr", Kind.App, version, newer, "newer"),
            new("vaporsoft/tool", Kind.App, version, newer, "pulled", "Forgets its settings"),
            new("vaporsoft/broken", null, null, Note: "damaged-record"),
            new("other/gone", Kind.App, version, Note: "catalog-gone"),
        ];
        return Verify(Terminal.Render(console => new ListScreen(console).Write(rows), color, width));
    }

    [Fact]
    public Task NothingInstalled() => Verify(Terminal.Render(console => new ListScreen(console).Write([])));
}
