using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class VersionTests
{
    private static SemVersion V(string value) => SemVersion.Parse(value)!.Value;

    [Fact]
    public void DefaultIsNotAVersion()
    {
        Assert.Throws<InvalidOperationException>(() => default(SemVersion).ToString());
        Assert.Throws<InvalidOperationException>(() => default(SemVersion).CompareTo(V("0.0.0")));
    }

    [Theory]
    [InlineData("1.2.3\n")]
    [InlineData("1.2.3-01")]
    [InlineData("1.2.3+build")]
    [InlineData("v1.2.3")]
    [InlineData("1.2.3-BETA")]
    [InlineData("01.2.3")]
    [InlineData("1.2.3-")]
    [InlineData("1.2.3-١")]
    public void Invalid(string text) => Assert.Null(SemVersion.Parse(text));

    [Fact]
    public void AtMost64Characters()
    {
        var text = "1.0.0-" + new string('9', 58);
        Assert.NotNull(SemVersion.Parse(text));
        Assert.Null(SemVersion.Parse(text + "0"));
    }

    [Fact]
    public void Precedence()
    {
        string[] values = ["1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-alpha.2", "1.0.0-alpha.10",
            "1.0.0-alpha.beta", "1.0.0-beta", "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0-rc.1",
            "1.0.0", "1.0.1-99999999999999999999", "1.0.1-100000000000000000000",
            "1.0.1-01a", "1.0.1", "1.9.0", "1.10.0", "99999999999999999999.0.0", "100000000000000000000.0.0"];
        var versions = values.Select(V).ToArray();
        Assert.Equal(versions, versions.Reverse().Order());
        Assert.Equal(values, versions.Select(v => v.ToString()));
    }

    [Theory]
    [InlineData("1.0.0 1.1.0-beta", null, "1.0.0")]
    [InlineData("0.8.0-alpha 0.9.0-alpha", null, "0.9.0-alpha")]
    [InlineData("1.0.0 1.1.0-beta 1.1.0-beta.2", "1.1.0-beta", "1.1.0-beta.2")]
    [InlineData("1.9.0 1.10.0", "1.9.0", "1.10.0")]
    [InlineData("2.0.0 2.1.0", "2.1.0", "2.0.0")]
    [InlineData("2.0.0", "2.0.0", null)]
    [InlineData("1.0.0", "2.0.0", null)]
    public void StandardChoices(string available, string? installed, string? expected)
    {
        var pulled = new Dictionary<SemVersion, string> { [V("2.1.0")] = "Bad release" };
        Assert.Equal(SemVersion.Parse(expected), VersionChoice.Choose(available.Split(' ').Select(V), pulled, SemVersion.Parse(installed)));
    }

    [Fact]
    public void ExactAndPrereleaseChoices()
    {
        SemVersion[] versions = [V("1.0.0"), V("1.1.0-beta"), V("2.0.0")];
        var pulled = new Dictionary<SemVersion, string> { [V("2.0.0")] = "Bad release" };
        Assert.Equal(V("1.1.0-beta"), VersionChoice.Choose(versions, pulled, includePrereleases: true));
        Assert.Equal(V("1.1.0-beta"), VersionChoice.Choose(versions, pulled, exact: V("1.1.0-beta")));
        Assert.Null(VersionChoice.Choose(versions, pulled, exact: V("2.0.0")));
    }
}
