namespace Vapor.Core.Tests;

/// <summary>
/// The two C# 15 features the design leans on, in the shapes it uses them. A case that is left out of either
/// <c>switch</c> stops the build. Delete this file once Vapor.Core has the real types.
/// </summary>
public sealed class LanguageTests
{
    private closed record Release(string Id);

    private sealed record AppRelease(string Id) : Release(Id);

    private sealed record ThemeRelease(string Id) : Release(Id);

    private sealed record Problem(string Code);

    private union Answer<T>(T, Problem) where T : notnull;

    private static Answer<Release> Find(string id) => id switch
    {
        "nfty" => new AppRelease(id),
        "themes" => new ThemeRelease(id),
        _ => new Problem("no-such-product"),
    };

    private static string Describe(Answer<Release> answer) => answer switch
    {
        Release release => release switch
        {
            AppRelease app => $"app {app.Id}",
            ThemeRelease theme => $"theme {theme.Id}",
        },
        Problem problem => problem.Code,
    };

    [Theory]
    [InlineData("nfty", "app nfty")]
    [InlineData("themes", "theme themes")]
    [InlineData("nothing", "no-such-product")]
    public void EveryCaseIsHandled(string id, string expected) => Assert.Equal(expected, Describe(Find(id)));
}
