using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Core.Versions;

namespace Vapor.Core.Tests;

public sealed class RemoveRulesTests
{
    private static Product Product(Kind kind, params Release[] releases) => new(ProductId.Parse("akira")!.Value, kind,
        "akira", "A library", "Someone", "MIT", null, null, null, null, new Dictionary<SemVersion, string>(), releases);

    [Fact]
    public void ALibraryGetsTheLinesToPaste()
    {
        var release = new LibraryRelease(SemVersion.Parse("1.0.0")!.Value,
            [new("nuget", "Vaporsoft.Akira", "types"), new("npm", "@vaporsoft/akira", null)]);
        var problem = RemoveRules.Refusal(Product(Kind.Library, release));
        Assert.Equal(ExitCode.WrongUse, problem?.Exit);
        Assert.Equal("dotnet remove package Vaporsoft.Akira\nnpm uninstall @vaporsoft/akira", problem?.Detail);
    }

    [Fact]
    public void AWebAppIsNotHandledYet() => Assert.Equal("kind-not-supported", RemoveRules.Refusal(Product(Kind.Web))?.Code);

    [Theory]
    [InlineData(Kind.App)]
    [InlineData(Kind.Theme)]
    public void TheRestCanSimplyNotBeThere(Kind kind) => Assert.Null(RemoveRules.Refusal(Product(kind)));
}
