using Vapor.Cli.Screen;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Tests;

public sealed class ProgressScreenTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Progress(bool moving) => Verify(Terminal.Render(console =>
    {
        using var screen = new ProgressScreen(console, moving);
        screen.Report(new(Stage.Download, 0, 85_000_000));
        screen.Report(new(Stage.Download, 85_000_000, 85_000_000));
        screen.Report(new(Stage.Unpack));
        screen.Report(new(Stage.Unpack, 210_000_000));
        screen.Report(new(Stage.Finish));
        screen.Complete();
    }, color: moving));
}
