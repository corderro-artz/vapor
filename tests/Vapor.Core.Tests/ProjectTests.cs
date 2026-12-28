using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Vapor.Tests;

namespace Vapor.Core.Tests;

/// <summary>The rules of the repository that no compiler checks.</summary>
public sealed partial class ProjectTests
{
    private static string Version { get; } = XDocument.Parse(Repository.Read("Directory.Build.props")).Descendants("Version").Single().Value;

    [GeneratedRegex(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(alpha|beta|rc)(\.([2-9]|[1-9][0-9]+))?)?\z")]
    private static partial Regex ValidVersion { get; }

    [Fact]
    public void TheVersionIsStrict() => Assert.Matches(ValidVersion, Version);

    [Fact]
    public void TheVersionHasItsLinesInTheChangelog() => Assert.Contains($"## {Version}", Repository.Read("CHANGELOG.md").Split('\n'));

    [Theory]
    [InlineData("0.0.0-alpha", true)]
    [InlineData("1.0.0-beta.2", true)]
    [InlineData("10.20.30", true)]
    [InlineData("v1.0.0", false)]
    [InlineData("1.0", false)]
    [InlineData("01.0.0", false)]
    [InlineData("1.0.0-beta.1", false)]
    [InlineData("1.0.0-preview", false)]
    [InlineData("1.0.0+1", false)]
    public void OnlyOneFormOfVersionCounts(string version, bool valid) => Assert.Equal(valid, ValidVersion.IsMatch(version));

    /// <summary>GitHub's own check of a tag's name, in .github/rulesets/version-tags-only.json.</summary>
    [Theory]
    [InlineData("v0.0.0-alpha", true)]
    [InlineData("v1.0.0", true)]
    [InlineData("v1.2.0-beta.2", true)]
    [InlineData("v1.0.0-rc.12", true)]
    [InlineData("v10.20.30", true)]
    [InlineData("v1.2.100", true)]
    [InlineData("v99.999.999-rc.99", true)]
    [InlineData("1.2.3", false)]
    [InlineData("V1.2.3", false)]
    [InlineData("v1", false)]
    [InlineData("v1.2", false)]
    [InlineData("v1.2.3.4", false)]
    [InlineData("v01.2.3", false)]
    [InlineData("v1.02.3", false)]
    [InlineData("v1.2.03", false)]
    [InlineData("v1a.2.3-alpha", false)]
    [InlineData("v1.2.3-preview", false)]
    [InlineData("v1.2.3-beta.0", false)]
    [InlineData("v1.2.3-beta.1", false)]
    [InlineData("v1.2.3-beta.02", false)]
    [InlineData("v1.2.3-beta.2x", false)]
    [InlineData("v1.2.3-alpha-beta", false)]
    [InlineData("v1.2.3-alpha.2.3", false)]
    [InlineData("v1.2.3+1", false)]
    [InlineData("release/v1.0.0", false)]
    [InlineData("latest", false)]
    public void GitHubOnlyAllowsTagsThatAreVersions(string tag, bool allowed)
    {
        using var rule = JsonDocument.Parse(Repository.Read(".github/rulesets/version-tags-only.json"));
        var patterns = rule.RootElement.GetProperty("conditions").GetProperty("ref_name").GetProperty("exclude")
            .EnumerateArray().Select(pattern => pattern.GetString()!).ToList();

        // Only plain characters and sets of digits: a * would let anything through.
        Assert.All(patterns, pattern => Assert.Matches(@"^refs/tags/v([a-z.-]|\[[012]-9\])+\z", pattern));
        Assert.Equal(allowed, patterns.Exists(pattern =>
            Regex.IsMatch($"refs/tags/{tag}", $@"^{pattern.Replace(".", @"\.", StringComparison.Ordinal)}\z")));
    }

    [Fact]
    public void CoreRefersToNothing()
    {
        Assert.Empty(Repository.References("Vapor.Core", "ProjectReference"));
        Assert.Empty(Repository.References("Vapor.Core", "PackageReference"));
    }
}
