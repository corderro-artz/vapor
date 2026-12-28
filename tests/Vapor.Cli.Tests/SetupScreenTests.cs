using Vapor.Cli.Screen;
using Vapor.Core.Plans;
using Vapor.Core.Versions;
using Vapor.Machine.Installed;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Tests;

public sealed class SetupScreenTests
{
    private static readonly SemVersion s_version = SemVersion.Parse("1.0.0")!.Value;

    private static readonly SetupStep[] s_steps =
    [
        new(SetupWork.Place, "1.0.0"), new(SetupWork.Clear, "C:/vapor/apps/vaporsoft/tool/.new-abc"), new(SetupWork.Command, "vapor"),
        new(SetupWork.Shortcut, "The tool"), new(SetupWork.Link, "vaporsoft/tool .settings"), new(SetupWork.Path, "C:/vapor/bin"),
    ];

    [Fact]
    public Task SetUp() => Verify(Terminal.Render(console =>
    {
        var screen = new SetupScreen(console, console);
        screen.Write(new(s_version, s_steps, null, null), check: false);
        screen.Write(new(s_version, [], null, null), check: false);
        screen.Write(new(s_version, s_steps, new("vapor", null, new("/usr/bin/vapor", true)), "export PATH=x"), check: false);
    }));

    [Fact]
    public Task Checked() => Verify(Terminal.Render(console =>
    {
        var screen = new SetupScreen(console, console);
        screen.Write(new(s_version, s_steps, new("vapor", "other/tool", null), null), check: true);
    }));
}
