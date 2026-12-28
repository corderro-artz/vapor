using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class UpgradeRulesTests
{
    private const string Windows = "win-x64";

    private static SemVersion V(string text) => SemVersion.Parse(text)!.Value;

    private static Sha256 Hash(char digit) => Sha256.Parse(new string(digit, 64))!.Value;

    private static Dictionary<string, SafePath> Paths(params string[] names) => names.ToDictionary(name => name, _ => SafePath.Parse("cli/Tool")!.Value);

    private static AppRelease App(string version, char hash = 'a') => new(V(version),
        new Dictionary<string, Download> { [Windows] = new("https://example.com/a.zip", Hash(hash), 1000, null) },
        Paths("tool"), Paths("Tool"), []);

    private static Product Tool(string[] pulled, params string[] versions) => new(ProductId.Parse("tool")!.Value, Kind.App, "Tool",
        "A tool", "Someone", "MIT", null, null, null, null, pulled.ToDictionary(V, _ => "Loses files"),
        [.. versions.Select(version => App(version))]);

    private static InstalledVersion Build(string version, char hash = 'a') => new(V(version), Hash(hash), Windows);

    private static InstalledProduct Have(string current, string? previous = null, string? skip = null) => new("vaporsoft",
        ProductId.Parse("tool")!.Value, Kind.App, Build(current),
        previous is null ? null : new(Build(previous), Paths("tool"), Paths("Tool"), []),
        skip is null ? null : V(skip), Paths("tool"), Paths("Tool"), []);

    private static string Chosen(InstalledProduct installed, Product product, Goal goal, string? exact = null) =>
        InstallRules.Choose(new("vaporsoft", product, exact is null ? null : V(exact), false, Windows) { Goal = goal }, installed) switch
        {
            Choice choice => choice switch
            {
                NewApp app => $"new {app.Release.Version}",
                OnDisk => "on disk",
                AlreadyInstalled there => $"stays skipped:{there.Skipped} pulled:{there.Pulled}",
            },
            Problem problem => problem.Code,
        };

    [Theory]
    [InlineData("1.0.0", null, null, Goal.UpgradeAll, "new 1.2.0")]
    [InlineData("1.2.0", null, null, Goal.UpgradeAll, "stays skipped: pulled:")]
    [InlineData("1.0.0", "1.2.0", "1.2.0", Goal.UpgradeAll, "stays skipped:1.2.0 pulled:")]
    [InlineData("1.0.0", "1.2.0", "1.2.0", Goal.Upgrade, "on disk")]
    [InlineData("1.0.0", "1.1.0", "1.1.0", Goal.UpgradeAll, "new 1.2.0")]
    public void Upgrades(string current, string? previous, string? skip, Goal goal, string expected) =>
        Assert.Equal(expected, Chosen(Have(current, previous, skip), Tool([], "1.2.0", "1.1.0", "1.0.0"), goal));

    [Theory]
    [InlineData("1.1.0", "new 1.0.0")]
    [InlineData("1.0.0", "new 1.1.0")]
    public void LeavesAPulledVersionAlsoForAnOlderOne(string current, string expected) =>
        Assert.Equal(expected, Chosen(Have(current), Tool([current], "1.1.0", "1.0.0"), Goal.UpgradeAll));

    [Fact]
    public void SaysWhyWhenThereIsNothingToGoTo() =>
        Assert.Equal("stays skipped: pulled:Loses files", Chosen(Have("1.0.0"), Tool(["1.0.0"], "1.0.0"), Goal.Upgrade));

    [Theory]
    [InlineData("1.0.0", "new 1.0.0")]
    [InlineData("1.1.0", "on disk")]
    [InlineData("9.0.0", "no-such-version")]
    public void ANamedVersionIsTheOneToHave(string exact, string expected) => Assert.Equal(expected,
        Chosen(Have("1.2.0", "1.1.0"), Tool([], "1.2.0", "1.1.0", "1.0.0"), Goal.Install, exact));

    [Fact]
    public void WarnsWhenTheVersionBeforeChanged()
    {
        var installed = Have("1.2.0") with { Previous = new(Build("1.1.0", 'b'), Paths(), Paths(), []) };
        Assert.Equal("hash-changed", Chosen(installed, Tool([], "1.2.0", "1.1.0"), Goal.Install, "1.1.0"));
    }
}
