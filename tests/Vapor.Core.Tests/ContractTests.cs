using Vapor.Core;
using Vapor.Core.Catalog;
using CatalogData = Vapor.Core.Catalog.Catalog;

namespace Vapor.Core.Tests;

public sealed class ContractTests
{
    [Fact]
    public void GoodCatalog()
    {
        var result = CatalogReader.Read(ContractFiles.Sample(Path.Combine(ContractFiles.Root, "good")));
        var catalog = result is CatalogData data ? data : throw new InvalidDataException("Catalog refused.");
        Assert.Empty(catalog.Notices);
        Assert.Equal(["other", "tool", "lib", "skin", "site"], catalog.Products.Select(p => p.Id.ToString()));
        var tool = catalog.Products[1];
        Assert.Equal("1.2.0", tool.Newest("win-x64").ToString());
        Assert.Equal("1.2.0", tool.Newest("win-arm64").ToString());
        Assert.Null(tool.Newest("linux-arm64"));
        Assert.Null(tool.Newest("osx-x64"));
        Assert.Equal("1.0.0", catalog.Products[3].Newest("linux-x64", "zed").ToString());
        Assert.Null(catalog.Products[3].Newest("linux-x64", "other"));
    }

    [Theory]
    [MemberData(nameof(ContractFiles.Cases), MemberType = typeof(ContractFiles))]
    public void SharedCases(string folder, string path, string expected)
    {
        var result = CatalogReader.Read(ContractFiles.Files(folder));
        if (expected is "stop" or "update")
        {
            var failure = result is Problem error ? error : throw new InvalidDataException("Expected refusal.");
            Assert.Equal(ExitCode.Failed, failure.Exit);
            Assert.Equal(expected == "update", failure == Problem.NewerFormat);
            return;
        }

        var catalog = result is CatalogData data ? data : throw new InvalidDataException("Catalog refused.");
        if (expected is "accept" or "ignore" or "check-on-install" or "no-versions")
        {
            Assert.Empty(catalog.Notices);
            Assert.Equal(5, catalog.Products.Count);
            if (expected == "no-versions") Assert.Empty(catalog.Products.Single(p => "packages/" + p.Id == path).Versions);
            return;
        }

        var notice = Assert.Single(catalog.Notices, n => n.Path == path || n.Path == path + "/about.json");
        Assert.Equal(expected == "skip-format", notice.Problem == Problem.NewerFormat);
        if (expected == "skip-program")
        {
            Assert.Equal("emacs", notice.Program);
            var release = Assert.IsType<ThemeRelease>(Assert.Single(catalog.Products[3].Versions));
            Assert.Equal(["vscode", "zed"], release.Downloads.Keys);
            return;
        }
        AssertRefused(catalog, notice.Path);
    }

    private static void AssertRefused(CatalogData catalog, string path)
    {
        var parts = path.Split('/');
        var product = catalog.Products.SingleOrDefault(p => p.Id.ToString() == parts[1]);
        if (parts[2] == "about.json") Assert.Null(product);
        else
        {
            Assert.NotNull(product);
            Assert.DoesNotContain(product.Versions, r => r.Version + ".json" == parts[2]);
        }
    }
}
