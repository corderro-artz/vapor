using Vapor.Core.Plans;
namespace Vapor.Machine.Tests;

internal static class Installed
{
    /// <summary>Everything is as it should be after an install, with nothing left over.</summary>
    internal static void IsComplete(Computer computer, string id, string folder)
    {
        var product = Assert.Single(computer.Records.All(), entry => entry.Id.ToString() == id).Product;
        Assert.NotNull(product);
        Assert.Equal(["1.0.0"], Directory.GetDirectories(Path.GetDirectoryName(folder)!).Select(Path.GetFileName));
        Assert.Equal(id, File.ReadAllText(Path.Combine(folder, "cli", Offer.File("Tool"))));
        Assert.Empty(Directory.GetFiles(computer.Folders.Cache));
        Assert.Equal(Path.Combine(folder, "cli", Offer.File("Tool")), computer.Command("tool").Program);
        if (!OperatingSystem.IsMacOS()) Assert.Equal(Path.Combine(folder, Offer.File("Tool.Desktop")), computer.Shortcut("The tool").Program);
    }

    /// <summary>The record, the command and the shortcut all say the same version.</summary>
    internal static void Is(Computer computer, InstalledProduct record, string folder, string version, string? before)
    {
        Assert.Equal(version, record.Current.Version.ToString());
        Assert.Equal(before, record.Previous?.Version.Version.ToString());
        Assert.Equal(Path.Combine(folder, "cli", Offer.File("Tool")), computer.Command("tool").Program);
        if (!OperatingSystem.IsMacOS()) Assert.Equal(Path.Combine(folder, Offer.File("Tool.Desktop")), computer.Shortcut("The tool").Program);
    }
}
