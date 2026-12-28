using Vapor.Machine.Systems;

namespace Vapor.Machine.Tests;

public sealed class UserPathTests : IDisposable
{
    private readonly DirectoryInfo _home = Directory.CreateTempSubdirectory("vapor home ");

    public void Dispose()
    {
        _home.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }

    private string At(params string[] parts) => Path.Combine([_home.FullName, .. parts]);

    private ProfilePath Profile(string shell, bool onPath = false) => new(At("bin"), onPath, new(_home.FullName, shell, null, null, false));

    [Theory]
    [InlineData("/bin/bash", ".bashrc")]
    [InlineData("/usr/bin/zsh", ".zshrc")]
    [InlineData("/usr/bin/fish", ".config/fish/config.fish")]
    public void AddsOneMarkedLineAndTakesItBack(string shell, string file)
    {
        var path = At(file.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "mine\n");
        var profile = Profile(shell);
        Assert.False(profile.Has());

        Assert.Null(profile.Add().ByHand);
        Assert.True(profile.Has());
        var lines = File.ReadAllLines(path);
        Assert.Equal("mine", lines[0]);
        Assert.Contains("bin'", lines[1], StringComparison.Ordinal);
        Assert.EndsWith("# added by vapor", lines[1], StringComparison.Ordinal);
        profile.Add();
        Assert.Equal(2, File.ReadAllLines(path).Length);

        profile.Remove();
        Assert.Equal("mine\n", File.ReadAllText(path));
    }

    [Fact]
    public void LeavesTheLineOfAnotherFolder()
    {
        Profile("/bin/bash").Add();
        var other = new ProfilePath(At("other"), false, new(_home.FullName, "/bin/bash", null, null, false));
        Assert.False(other.Has());
        other.Remove();
        Assert.True(Profile("/bin/bash").Has());
    }

    [Fact]
    public void StartsOnALineOfItsOwn()
    {
        File.WriteAllText(At(".bashrc"), "mine");
        Profile("/bin/bash").Add();
        Assert.Equal("mine", File.ReadAllLines(At(".bashrc"))[0]);
    }

    [Fact]
    public void SaysTheLineForAShellItDoesNotKnow()
    {
        var change = Profile("/bin/tcsh").Add();
        Assert.False(change.Changed);
        Assert.Contains(At("bin"), change.ByHand, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_home.FullName));
    }

    [Fact]
    public void ChangesNothingWhenItIsOnThePathAlready()
    {
        var profile = Profile("/bin/bash", onPath: true);
        Assert.True(profile.Has());
        Assert.False(profile.Add().Changed);
        Assert.Empty(Directory.GetFileSystemEntries(_home.FullName));
    }

    [Fact]
    public void AFolderNameCannotBecomeACommand()
    {
        var profile = new ProfilePath(At("it's $(here)"), false, new(_home.FullName, "/bin/bash", null, null, false));
        profile.Add();
        Assert.Contains("""export PATH='""", File.ReadAllText(At(".bashrc")), StringComparison.Ordinal);
        Assert.Contains("""it'\''s $(here)""", File.ReadAllText(At(".bashrc")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "C:\\vapor\\bin")]
    [InlineData("%USERPROFILE%\\tools;C:\\other", "%USERPROFILE%\\tools;C:\\other;C:\\vapor\\bin")]
    [InlineData("C:\\other;", "C:\\other;C:\\vapor\\bin")]
    public void AddsAtTheEndAndKeepsWhatIsWritten(string before, string after) => Assert.Equal(after, PathList.Add(before, "C:\\vapor\\bin"));

    [Fact]
    public void KnowsAFolderHoweverItIsWritten()
    {
        Assert.Equal("C:\\vapor\\bin\\", PathList.Add("C:\\vapor\\bin\\", "C:\\vapor\\bin"));
        Assert.Equal("C:\\a;C:\\b", PathList.Remove("C:\\a;\"C:\\vapor\\bin\\\";C:\\b", "C:\\vapor\\bin"));
    }
}
