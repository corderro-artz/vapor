using Vapor.Core.Catalog;
using Vapor.Core.Safety;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class AppContentsTests
{
    private static readonly AppRelease s_app = new(SemVersion.Parse("1.0.0")!.Value, new Dictionary<string, Download>(),
        new Dictionary<string, SafePath> { ["tool"] = SafePath.Parse("cli/Tool.Cli")!.Value },
        new Dictionary<string, SafePath> { ["Tool"] = SafePath.Parse("Tool.Desktop")!.Value },
        [SafePath.Parse(".tool")!.Value]);

    private static Problem? Check(string platform, params string[] files) =>
        AppContents.Check(s_app, platform, files.ToHashSet(StringComparer.Ordinal));

    [Fact]
    public void EveryProgramHasToBeThere()
    {
        Assert.Null(Check("linux-x64", "cli/Tool.Cli", "Tool.Desktop", "readme"));
        Assert.Null(Check("win-x64", "cli/Tool.Cli.exe", "Tool.Desktop.exe"));
        Assert.Equal(Problem.MissingProgram with { Detail = "cli/Tool.Cli.exe" }, Check("win-arm64", "cli/Tool.Cli", "Tool.Desktop.exe"));
        Assert.Equal(Problem.MissingProgram with { Detail = "Tool.Desktop" }, Check("linux-x64", "cli/Tool.Cli"));
    }

    [Theory]
    [InlineData(".tool", false)]
    [InlineData(".tool/settings.json", false)]
    [InlineData(".TOOL/settings.json", false)]
    [InlineData(".toolbox/settings.json", true)]
    [InlineData("cli/.tool/settings.json", true)]
    public void AKeptFolderIsNeverInTheArchive(string file, bool allowed) =>
        Assert.Equal(allowed ? null : Problem.KeptFolderInside with { Detail = ".tool" },
            Check("linux-x64", "cli/Tool.Cli", "Tool.Desktop", file));
}
