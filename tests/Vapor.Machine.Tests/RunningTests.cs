using Vapor.Machine.Installed;

namespace Vapor.Machine.Tests;

public sealed class RunningTests : InstallCase
{
    [Fact]
    public void SeesAProgramThatRunsFromAFolder()
    {
        var folder = Path.Combine(Folders.Root, "some folder");
        Assert.False(Running.From(folder));
        using (RunningProgram.In(folder))
        {
            Assert.True(Running.From(folder));
            Assert.False(Running.From(folder + " too"));
        }
        Assert.False(Running.From(folder));
    }

    [Fact]
    public async Task AVersionThatIsRunningStaysUntilItIsClosed()
    {
        var offer = Make();
        await Install(offer);
        var left = VersionFolder(version: "0.9.0");
        using (RunningProgram.In(left))
        {
            await Installer(offer).MendAsync(Assert.Single(Computer.Records.All()).Product!, Stop);
            Assert.True(Directory.Exists(left));
        }
        await Installer(offer).MendAsync(Assert.Single(Computer.Records.All()).Product!, Stop);
        Assert.False(Directory.Exists(left));
    }
}
