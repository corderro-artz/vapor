using System.Runtime.Versioning;

namespace Vapor.Machine.Tests;

public sealed class UnpackModeTests : UnpackCase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyAProgramMayBeRun(bool zip)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Windows has no such mark.");
            return;
        }
        // 0o4777 with the set-user mark, 0o644 and 0o666.
        Unpack(Pack(zip, new("marked", Mode: 2559), new("named"), new("plain", Mode: 438)), programs: ["named"]);
        const UnixFileMode Run = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        var all = Run | (UnixFileMode)438 | UnixFileMode.SetUser;
        [UnsupportedOSPlatform("windows")]
        UnixFileMode Mode(string name) => File.GetUnixFileMode(Path.Combine(Target, name)) & all;
        Assert.True(Mode("marked").HasFlag(UnixFileMode.UserExecute));
        Assert.False(Mode("marked").HasFlag(UnixFileMode.SetUser));
        Assert.Equal(Mode("marked"), Mode("named"));
        Assert.Equal((UnixFileMode)0, Mode("plain") & Run);
    }
}
