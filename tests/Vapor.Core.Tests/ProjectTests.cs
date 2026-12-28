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

    [Fact]
    public void CoreRefersToNothing()
    {
        Assert.Empty(Repository.References("Vapor.Core", "ProjectReference"));
        Assert.Empty(Repository.References("Vapor.Core", "PackageReference"));
    }
}
