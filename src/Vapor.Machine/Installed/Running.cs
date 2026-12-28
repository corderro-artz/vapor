using System.ComponentModel;
using System.Diagnostics;

namespace Vapor.Machine.Installed;

/// <summary>Whether a program is open, which a removal has to know.</summary>
internal static class Running
{
    /// <summary>Some program's own file is in this folder, or below it.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="exceptMe">vapor taking itself off doesn't count.</param>
    internal static bool From(string folder, bool exceptMe = false)
    {
        var full = Path.GetFullPath(folder);
        // Linux and macOS name a program by where its file really is, and Windows by the way it was started.
        string[] inside = [full + Path.DirectorySeparatorChar, Real(full) + Path.DirectorySeparatorChar];
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
#pragma warning disable RS0030 // Programs are only asked where their file is. Nothing is started.
        var programs = Process.GetProcesses();
        try
        {
            return programs.Where(program => !exceptMe || program.Id != Environment.ProcessId).Select(FileOf).Any(file => file is not null && inside.Any(start => file.StartsWith(start, comparison)));
        }
        finally
        {
            foreach (var program in programs) program.Dispose();
        }
    }

    private static string? FileOf(Process program)
    {
        try
        {
            return program.MainModule?.FileName;
        }
        // It belongs to somebody else, or it ended just now.
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }
#pragma warning restore RS0030

    /// <summary>The same folder without any link on the way to it.</summary>
    private static string Real(string folder)
    {
        if (Path.GetDirectoryName(folder) is not { } parent) return folder;
        var path = Path.Combine(Real(parent), Path.GetFileName(folder));
        var there = new DirectoryInfo(path);
        return there.LinkTarget is null ? path : there.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? path;
    }
}
