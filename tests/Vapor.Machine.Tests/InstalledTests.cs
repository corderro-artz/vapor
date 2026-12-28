using Vapor.Core;
using Vapor.Machine.Installed;
using Vapor.Machine.Systems;

namespace Vapor.Machine.Tests;

public sealed class InstalledTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("vapor-test-");

    public void Dispose() => _root.Delete(recursive: true);

    private string At(params string[] parts) => Path.Combine([_root.FullName, .. parts]);

    [Fact]
    public async Task OnlyOneHasTheLock()
    {
        var stop = TestContext.Current.CancellationToken;
        var clock = new NoWaiting();
        var said = 0;
        using (await LockFile.TakeAsync(At("lock"), clock, () => said++, stop))
        {
            var problem = await Assert.ThrowsAsync<ProblemException>(() => LockFile.TakeAsync(At("lock"), clock, () => said++, stop));
            Assert.Equal(Problem.Busy, problem.Problem);
            Assert.Equal(1, said);
            Assert.Equal(TimeSpan.FromMinutes(1), clock.Waits.Aggregate(TimeSpan.Zero, (sum, wait) => sum + wait));
        }
        using var again = await LockFile.TakeAsync(At("lock"), clock, () => said++, stop);
        Assert.Equal(1, said);
    }

    [Fact]
    public void KeepsTheNewestTwentyLogs()
    {
        for (var i = 10; i < 35; i++) File.WriteAllText(At($"20200101-0000{i}-000-1.txt"), "old");
        var log = new Log(_root.FullName, TimeProvider.System);
        log.Add("before");
        Assert.Null(log.Path);
        log.Keep();
        log.Add("after\u001b[2J");
        Assert.Equal(20, _root.GetFiles().Length);
        Assert.Contains(_root.GetFiles(), file => file.FullName == log.Path);
        Assert.Equal(["before", "after?[2J"], File.ReadAllLines(log.Path!).Select(line => line[14..]));
    }

    [Fact]
    public void SaysWhichProgramATerminalWouldStart()
    {
        var ending = OperatingSystem.IsWindows() ? ".CMD" : "";
        foreach (var folder in (string[])["first", "bin", "last"])
        {
            Directory.CreateDirectory(At(folder));
            File.WriteAllText(At(folder, "tool" + ending), "");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(At(folder, "tool"), UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }
        SearchPath Path(params string[] folders) =>
            new(string.Join(System.IO.Path.PathSeparator, folders.Select(folder => At(folder))), At("bin"), [ending]);

        Assert.Equal(new(At("first", "tool" + ending), true), Path("first", "bin", "last").Find("tool"));
        Assert.Equal(new(At("last", "tool" + ending), false), Path("bin", "last").Find("tool"));
        Assert.Null(Path("bin").Find("tool"));
        Assert.Null(Path("first").Find("other"));
        Assert.True(Path("first", "bin").HasCommands);
        Assert.False(Path("first").HasCommands);
    }
}
