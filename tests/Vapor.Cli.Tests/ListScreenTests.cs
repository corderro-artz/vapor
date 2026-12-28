using Vapor.Cli.Commands;
using Vapor.Cli.Screen;
using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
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
            new("vaporsoft/akira", Kind.App, version, newer, "rolled-back"),
        ];
        return Verify(Terminal.Render(console => new ListScreen(console).Write(rows), color, width));
    }

    [Theory]
    [InlineData(null, "newer")]
    [InlineData("0.0.2", "newer")]
    [InlineData("9.0.0", "rolled-back")]
    public void SaysThatWhatIsNewerWasLeft(string? skip, string note)
    {
        var catalog = Sample.Read();
        var product = catalog.Products.First(product => product.Kind == Kind.App && product.Versions.Count > 0);
        var installed = new InstalledProduct(catalog.Name, product.Id, Kind.App,
            new(SemVersion.Parse("0.0.1")!.Value, Sha256.Parse(new string('a', 64))!.Value, Session.Platform), null,
            skip is null ? null : SemVersion.Parse(skip), new Dictionary<string, SafePath>(), new Dictionary<string, SafePath>(), []);
        Assert.Equal(note, Listing.Describe(new(catalog.Name, product.Id, installed), catalog).Note);
    }

    [Fact]
    public Task NothingInstalled() => Verify(Terminal.Render(console => new ListScreen(console).Write([])));
}
