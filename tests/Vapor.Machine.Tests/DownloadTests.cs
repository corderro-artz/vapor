using Vapor.Core;

namespace Vapor.Machine.Tests;

public sealed class DownloadTests : DownloadCase
{
    [Fact]
    public async Task MakesTheCacheFolderTheFirstTime()
    {
        Folder.Delete();
        Server.Whole();
        await IsTheFile(Fetch());
    }

    [Fact]
    public async Task GivesTheFileOnceItIsChecked()
    {
        Server.Whole();
        await IsTheFile(Fetch());
        Assert.Equal([Address], Server.Asked);
    }

    [Fact]
    public async Task SaysHowFarItIs()
    {
        Server.Whole();
        var seen = new List<long>();
        await Downloader.FetchAsync(Named(), false, new Steps(seen), TestContext.Current.CancellationToken);
        Assert.Equal(Content.Length, seen[^1]);
        Assert.Equal(seen.Order(), seen);
    }

    [Fact]
    public async Task DoesNotAskAgainForAFileThatIsAlreadyHere()
    {
        Server.Whole();
        await Fetch();
        await IsTheFile(Fetch(offline: true));
        Assert.Single(Server.Asked);
    }

    [Fact]
    public async Task OfflineWithoutTheFileIsRefused()
    {
        Assert.Equal(Problem.NotDownloaded, await Refused(offline: true));
        Assert.Empty(Server.Asked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GoesOnWhereItStopped(bool silent)
    {
        Server.Break(100_000, silent);
        Server.Rest(100_000);
        var downloader = silent ? Impatient() : Downloader;
        await IsTheFile(downloader.FetchAsync(Named(), false, null, TestContext.Current.CancellationToken));
        Assert.Equal([Address, Address + " bytes=100000-"], Server.Asked);
    }

    [Fact]
    public async Task GoesOnInALaterRun()
    {
        Server.Break(100_000);
        for (var i = 0; i < 3; i++) Server.NoNetwork();
        Assert.Equal(Problem.Unreachable, await Refused());

        Server.Rest(100_000);
        var later = Later();
        await IsTheFile(later.FetchAsync(Named(), false, null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task StartsAgainWhenTheServerHasAnotherNamed()
    {
        Server.Break(100_000);
        Server.Rest(100_000, "\"two\"");
        Server.Whole("\"two\"");
        await IsTheFile(Fetch());
        Assert.Equal([Address, Address + " bytes=100000-", Address], Server.Asked);
    }

    [Fact]
    public async Task StartsAgainWhenTheServerSendsEverything()
    {
        Server.Break(100_000);
        Server.Whole();
        await IsTheFile(Fetch());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("W/\"one\"")]
    public async Task StartsAgainWithoutAMarkThatCanBeTrusted(string? tag)
    {
        Server.Break(100_000, tag: tag);
        Server.Whole();
        await IsTheFile(Fetch());
        Assert.Equal([Address, Address], Server.Asked);
    }

    [Fact]
    public async Task TriesThreeTimesMoreAndWaitsLonger()
    {
        for (var i = 0; i < 4; i++) Server.Status(503);
        Assert.Equal(Problem.Unreachable, await Refused());
        Assert.Equal(4, Server.Asked.Count);
        Assert.Equal(3, Clock.Waits.Count);
    }

    [Fact]
    public async Task WaitsAsLongAsTheServerSays()
    {
        Server.Status(429, TimeSpan.FromSeconds(17));
        Server.Whole();
        await IsTheFile(Fetch());
        Assert.Equal([TimeSpan.FromSeconds(17)], Clock.Waits);
    }

    [Fact]
    public async Task DoesNotWaitForAnHour()
    {
        Server.Status(429, TimeSpan.FromHours(1));
        Assert.Equal(Problem.Unreachable, await Refused());
        Assert.Single(Server.Asked);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(403)]
    public async Task DoesNotTryAgainForAFileThatIsNotThere(int status)
    {
        Server.Status(status);
        Assert.Equal("download-missing", (await Refused()).Code);
        Assert.Single(Server.Asked);
    }

    [Fact]
    public async Task RefusesAnotherFileAndForgetsIt()
    {
        Server.Whole();
        var problem = await Refused(Named(content: [1]));
        Assert.Equal("hash-mismatch", problem.Code);
        Assert.Equal(ExitCode.Refused, problem.Exit);
        Assert.Contains(Named().Hash.ToString(), problem.Detail, StringComparison.Ordinal);
        Assert.Empty(Folder.GetFiles());
        Assert.Single(Server.Asked);
    }

    [Fact]
    public async Task StopsAtTheFirstByteTooMany()
    {
        Server.Endless();
        Assert.Equal(Problem.WrongSize, await Refused());
        Assert.Empty(Folder.GetFiles());
    }

    [Fact]
    public async Task RefusesAFileThatIsTooShort()
    {
        Server.Bytes(Content[..^1]);
        Assert.Equal(Problem.WrongSize, await Refused());
        Assert.Empty(Folder.GetFiles());
    }

    [Fact]
    public async Task FollowsAnAddressToAnother()
    {
        Server.SendOn("https://files.example.com/1");
        Server.Whole();
        await IsTheFile(Fetch());
        Assert.Equal([Address, "https://files.example.com/1"], Server.Asked);
    }

    [Fact]
    public async Task RefusesToLeaveHttps()
    {
        Server.SendOn("http://example.com/tool.zip");
        Assert.Equal(Problem.UnsafeAddress, await Refused());
        Assert.Single(Server.Asked);
    }

    [Fact]
    public async Task RefusesToBeSentOnForEver()
    {
        for (var i = 0; i < 20; i++)
            Server.SendOn(Address);
        Assert.Equal(Problem.UnsafeAddress, await Refused());
        Assert.Equal(11, Server.Asked.Count);
    }

    [Fact]
    public async Task StopsWhenAskedAndKeepsWhatIsHere()
    {
        Server.Break(100_000, silent: true);
        using var stop = new CancellationTokenSource();
        var stopping = new Steps([], stop.Cancel);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Downloader.FetchAsync(Named(), false, stopping, stop.Token));
        Assert.Single(Server.Asked);
        Assert.NotEqual(0, Folder.GetFiles("*.part").Single().Length);
    }
}
