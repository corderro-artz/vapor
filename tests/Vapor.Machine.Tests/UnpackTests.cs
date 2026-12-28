using System.Formats.Tar;
using Vapor.Core;
using Vapor.Machine.Unpacking;

namespace Vapor.Machine.Tests;

/// <summary>Every archive that has to be refused, and the ones that must not be.</summary>
public sealed class UnpackTests : UnpackCase
{
    private Problem Refused(string archive, Limits? limits = null) =>
        Assert.Throws<ProblemException>(() => Unpack(archive, limits: limits)).Problem;

    private string[] OnDisk() => [.. Directory.EnumerateFiles(Target, "*", SearchOption.AllDirectories)
        .Select(path => Path.GetRelativePath(Target, path).Replace('\\', '/')).Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WritesFilesAndFolders(bool zip)
    {
        var files = Unpack(Pack(zip, new("empty/", "", TarEntryType.Directory), new("tool", "hello"), new("lib/deep/part.dll", "part")));
        Assert.Equal(["lib/deep/part.dll", "tool"], OnDisk());
        Assert.Equal(["lib/deep/part.dll", "tool"], files.Order(StringComparer.Ordinal));
        Assert.Equal("hello", File.ReadAllText(Path.Combine(Target, "tool")));
        Assert.True(Directory.Exists(Path.Combine(Target, "empty")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TakesTheProductOutOfItsFolder(bool zip)
    {
        var files = Unpack(Pack(zip, new("tool-1/", "", TarEntryType.Directory), new("tool-1/bin/tool"), new("tool-10/other"),
            new("README")), "tool-1");
        Assert.Equal(["bin/tool"], OnDisk());
        Assert.Equal(["bin/tool"], files);
    }

    [Fact]
    public void ReadsABackslashAsASlash()
    {
        Unpack(Zip(new("lib\\", "", TarEntryType.Directory), new("lib\\part.dll")));
        Assert.Equal(["lib/part.dll"], OnDisk());
    }

    [Theory]
    [InlineData("../out")]
    [InlineData("a/../../out")]
    [InlineData("a\\..\\..\\out")]
    [InlineData("/etc/out")]
    [InlineData("\\\\server\\share\\out")]
    [InlineData("C:/out")]
    [InlineData("C:out")]
    [InlineData("a//out")]
    [InlineData("./out")]
    [InlineData("a/CON")]
    [InlineData("nul.txt")]
    [InlineData("a/COM1.dll")]
    [InlineData("out.")]
    [InlineData("out ")]
    [InlineData("a:stream")]
    [InlineData("what?")]
    [InlineData("a\u0001b")]
    [InlineData("gnp.\u202Eexe")]
    public void RefusesAPathThatIsNotSafe(string name)
    {
        Assert.Equal(Problem.BadArchive, Refused(Zip(new("good"), new(name))) with { Detail = null });
        Directory.Delete(Target, recursive: true);
        Assert.Equal(Problem.BadArchive, Refused(Tar(new("good"), new(name))) with { Detail = null });
        Assert.Equal(["a.tar.gz", "a.zip", "in"], Root.EnumerateFileSystemInfos().Select(item => item.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RefusesANameThatNoDiskCanHold(bool zip) =>
        Assert.Equal("bad-archive", Refused(Pack(zip, new Entry(new string('a', 256)))).Code);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChecksWhatIsOutsideTheFolderToo(bool zip)
    {
        var archive = Pack(zip, new("tool/good"), new("../out"));
        Assert.Throws<ProblemException>(() => Unpack(archive, "tool"));
    }

    [Theory]
    [InlineData(TarEntryType.SymbolicLink)]
    [InlineData(TarEntryType.HardLink)]
    [InlineData(TarEntryType.CharacterDevice)]
    [InlineData(TarEntryType.BlockDevice)]
    [InlineData(TarEntryType.Fifo)]
    public void RefusesALinkOrDeviceInATar(TarEntryType type) =>
        Assert.Equal("bad-archive", Refused(Tar(new("good"), new("other", "good", type))).Code);

    [Theory]
    [InlineData(TarEntryType.SymbolicLink)]
    [InlineData(TarEntryType.CharacterDevice)]
    public void RefusesALinkOrDeviceInAZip(TarEntryType type) =>
        Assert.Equal("bad-archive", Refused(Zip(new("good"), new("other", "good", type))).Code);

    [Fact]
    public void RefusesAWindowsLinkInAZip()
    {
        var path = Zip(new Entry("good"));
        Packer.AddWindowsLink(path);
        Assert.Equal("bad-archive", Refused(path).Code);
    }

    [Theory]
    [InlineData("a/file", "a/file")]
    [InlineData("a/file", "A/FILE")]
    [InlineData("a", "a/file")]
    [InlineData("a/file", "A")]
    public void RefusesTwoEntriesForOnePlace(string first, string second)
    {
        Assert.Equal("bad-archive", Refused(Zip(new Entry(first), new Entry(second))).Code);
        Directory.Delete(Target, recursive: true);
        Assert.Equal("bad-archive", Refused(Tar(new Entry(first), new Entry(second))).Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CountsBytesAsTheyComeOut(bool zip)
    {
        var archive = Pack(zip, new("a", new string('a', 600)), new("b", new string('b', 600)));
        Assert.Equal("bad-archive", Refused(archive, new(1199)).Code);
        Directory.Delete(Target, recursive: true);
        Assert.Equal(2, Unpack(archive, limits: new(1200)).Count);
    }

    [Fact]
    public void DoesNotBelieveTheSizeAZipClaims()
    {
        var path = Zip(new Entry("bomb", new string('a', 1_000_000)));
        Packer.ClaimTenBytes(path);
        Assert.Equal("bad-archive", Refused(path, new(1000)).Code);
        Assert.True(!File.Exists(Path.Combine(Target, "bomb")) || new FileInfo(Path.Combine(Target, "bomb")).Length <= 1000);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CountsEntries(bool zip)
    {
        var archive = Pack(zip, new("a"), new("b/", "", TarEntryType.Directory), new("c"));
        Assert.Equal("bad-archive", Refused(archive, new(Entries: 2)).Code);
    }

    /// <summary>A zip says how many there are, so not one folder has to be made to find out.</summary>
    [Fact]
    public void CountsAZipBeforeWriting()
    {
        var archive = Zip(new("a"), new("b/", "", TarEntryType.Directory), new("c"));
        Assert.Equal("bad-archive", Refused(archive, new(Entries: 2)).Code);
        Assert.Empty(Directory.GetFileSystemEntries(Target));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RefusesAnArchiveThatIsCutShort(bool zip)
    {
        var path = Pack(zip, new Entry("a", string.Concat(Enumerable.Range(0, 5000))));
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..1000]);
        Assert.Equal("bad-archive", Refused(path).Code);
    }

    [Fact]
    public void WantsAFolderOfItsOwn()
    {
        Directory.CreateDirectory(Target);
        var archive = Zip(new Entry("a"));
        Assert.Throws<IOException>(() => Unpack(archive));
    }
}
