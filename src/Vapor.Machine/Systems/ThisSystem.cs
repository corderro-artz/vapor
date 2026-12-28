using Vapor.Machine.Installed;
using Vapor.Machine.Systems.Windows;

namespace Vapor.Machine.Systems;

internal static class ThisSystem
{
    /// <param name="folders">Where things go.</param>
    /// <param name="launcher">The Windows launcher, which other systems don't need.</param>
    internal static ISystem Find(Folders folders, string launcher)
    {
        if (OperatingSystem.IsWindows()) return new WindowsSystem(folders, launcher);
        return OperatingSystem.IsMacOS() ? new MacSystem(folders) : new LinuxSystem(folders);
    }
}
