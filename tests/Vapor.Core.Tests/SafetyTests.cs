using Vapor.Core.Safety;

namespace Vapor.Core.Tests;

public sealed class SafetyTests
{
    [Theory]
    [InlineData("\u001b[2J")]
    [InlineData("\u061c")]
    [InlineData("\u009b")]
    [InlineData("\u202e")]
    [InlineData("\u200b")]
    [InlineData("\u2069")]
    [InlineData("\ufeff")]
    [InlineData("\u2028")]
    public void UnsafeTextIsRefusedAndCannotRepaintTheTerminal(string input)
    {
        Assert.False(SafeText.Valid("a" + input + "b", 100));
        Assert.Equal("a?" + input[1..] + "b", SafeText.Display("a" + input + "b"));
    }

    [Fact]
    public void LengthCountsCodePoints()
    {
        Assert.True(SafeText.Valid("a😀", 2));
        Assert.False(SafeText.Valid("a😀", 1));
        Assert.False(SafeText.Valid("a ", 2));
    }

    [Theory]
    [InlineData("a/../b")]
    [InlineData("C:/tool")]
    [InlineData("a\\b")]
    [InlineData("a//b")]
    [InlineData("x/COM1.txt")]
    [InlineData("NUL")]
    [InlineData("a /b")]
    [InlineData("a.")]
    [InlineData("a\u0000")]
    public void UnsafePaths(string path) => Assert.Null(SafePath.Parse(path));

    [Theory]
    [InlineData("cli/Nfty.Cli")]
    [InlineData("My App/tool")]
    [InlineData(".nfty")]
    public void RelativePaths(string path) => Assert.Equal(path, SafePath.Parse(path).ToString());
}
