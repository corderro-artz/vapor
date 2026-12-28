using Vapor.Core;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Tests;

public sealed class SelfRemovalTests : SetupCase
{
    [Fact]
    public async Task VaporGoesLast()
    {
        await Run(Download());
        await Install(Make());
        var refused = await Assert.ThrowsAsync<ProblemException>(() => Remover().RemoveAsync("vaporsoft", s_vapor, false, Stop));
        Assert.Equal(Problem.OthersInstalled.Code, refused.Problem.Code);
        Assert.Equal(["vaporsoft/tool"], Remover().Others());

        await Remover().RemoveAsync("vaporsoft", ProductId.Parse("tool")!.Value, false, Stop);
        await Remover().RemoveAsync("vaporsoft", s_vapor, false, Stop);
        Assert.Null(Computer.Records.Find("vaporsoft", s_vapor));
        Assert.False(Directory.Exists(Path.Combine(Folders.Root, "apps", "vaporsoft", "vapor")));
        Assert.False(File.Exists(Computer.CommandPath("vapor")));
        Assert.False(File.Exists(Computer.CommandPath("vaporsoft")));
    }
}
