using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Tests;

public sealed class LinuxShortcutTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("vapor-test-");

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public void ALinuxShortcutSaysExactlyWhatToStart()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has shortcuts of its own.");
        var folders = Folders.Under(_root.FullName);
        var system = new LinuxSystem(folders);
        const string Program = "/home/a b/100%/$x`\"\\y/Tool";
        system.MakeShortcut(new("Tool", Program, "id"));
        Assert.Equal(new(true, Program), system.Shortcut("Tool"));
        var text = File.ReadAllLines(Path.Combine(folders.Shortcuts, "vapor-Tool.desktop"));
        Assert.Contains(@"Exec=""/home/a b/100%%/\\$x\\`\\""\\\\y/Tool""", text);
    }
}
