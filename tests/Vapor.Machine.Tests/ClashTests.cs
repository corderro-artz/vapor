using Vapor.Core;
using Vapor.Core.Plans;

namespace Vapor.Machine.Tests;

/// <summary>Somebody else already has the place that a command or shortcut wants.</summary>
public sealed class ClashTests : InstallCase
{
    [Fact]
    public async Task ACommandOfAnotherProductGoesToTheNewerOne()
    {
        await Install(Make("older"));
        var offer = Make();
        Assert.Equal("vaporsoft/older", Assert.Single(Plan(offer.Request).Clashes).Product);
        // The older one has the shortcut, and keeps it.
        Assert.Equal(OperatingSystem.IsMacOS() ? [] : ["The tool"], Plan(offer.Request).SkippedShortcuts);

        await Install(offer, allowClash: true);
        Assert.Contains("tool", Path.GetRelativePath(Folders.Root, Computer.Command("tool").Program!).Split(Path.DirectorySeparatorChar));
        var records = Computer.Records.All().ToDictionary(entry => entry.Id.ToString(), entry => entry.Product!);
        Assert.Empty(records["older"].Commands);
        Assert.Equal(["tool"], records["tool"].Commands.Keys);
        Assert.Empty(records["tool"].Shortcuts);
    }

    [Fact]
    public async Task AFileThatVaporDidNotMakeIsNeverReplaced()
    {
        Directory.CreateDirectory(Folders.Commands);
        var file = Path.Combine(Folders.Commands, Program("tool"));
        File.WriteAllText(file, "somebody else's");
        Assert.True(Look(Make().Request) is Problem problem && problem.Code == "command-in-the-way");
        Assert.Equal("somebody else's", await File.ReadAllTextAsync(file, Stop));
    }

    [Fact]
    public async Task AShortcutThatVaporDidNotMakeStays()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS has no shortcuts yet.");
        Directory.CreateDirectory(Folders.Shortcuts);
        var file = Path.Combine(Folders.Shortcuts, OperatingSystem.IsWindows() ? "The tool.lnk" : "vapor-The tool.desktop");
        File.WriteAllText(file, "somebody else's");
        var offer = Make();
        Assert.Equal(["The tool"], Plan(offer.Request).SkippedShortcuts);
        await Install(offer);
        Assert.Equal("somebody else's", await File.ReadAllTextAsync(file, Stop));
    }

    [Fact]
    public async Task APlanThatNoLongerFitsIsNotCarriedOut()
    {
        var offer = Make();
        var plan = Plan(offer.Request);
        await Install(offer);
        var problem = await Assert.ThrowsAsync<ProblemException>(() => CarryOut(offer, plan));
        Assert.Equal(Problem.Changed, problem.Problem);
    }

    [Fact]
    public async Task AClashThatNobodyAgreedToStopsIt()
    {
        var offer = Make();
        var plan = Plan(offer.Request);
        await Install(Make("older"));
        // Without a shortcut both plans are for the same record.
        if (!OperatingSystem.IsMacOS()) plan = Plan(offer.Request) with { Clashes = [] };
        var problem = await Assert.ThrowsAsync<ProblemException>(() => CarryOut(offer, plan));
        Assert.Equal("command-taken", problem.Problem.Code);
        IsInstalled("older");
    }
}
