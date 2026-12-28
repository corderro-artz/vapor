using Vapor.Core;
using Vapor.Core.Safety;

namespace Vapor.Machine.Unpacking;

/// <summary>The new folder that an archive goes into. It checks each entry and counts what really comes out.</summary>
internal sealed class Place(string root, Wanted wanted, Limits limits, IProgress<long>? progress, CancellationToken stop)
{
    private readonly byte[] _buffer = new byte[81920];
    private readonly Dictionary<string, bool> _seen = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _files = new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private long _bytes;
    private int _entries;

    internal IReadOnlySet<string> Files => _files;

    internal static ProblemException TooMany() => Refuse("The archive", "has more entries than is allowed");

    internal static ProblemException Refuse(string name, string reason) =>
        new(Problem.BadArchive with { Detail = $"{SafeText.Display(name)} {reason}." });

    internal void AddFolder(string name)
    {
        var path = Check(name);
        Note(name, path, isFile: false);
        if (InProduct(path) is { } inside) Directory.CreateDirectory(Path.Combine(root, inside));
    }

    internal void AddFile(string name, Func<Stream> open, bool marked)
    {
        var path = Check(name);
        Note(name, path, isFile: true);
        if (InProduct(path) is not { } inside) return;
        var target = Path.Combine(root, inside);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        using var source = open();
        using var file = new FileStream(target, Options(marked || wanted.Programs.Contains(inside)));
        int count;
        while ((count = source.Read(_buffer)) != 0)
        {
            stop.ThrowIfCancellationRequested();
            _bytes += count;
            if (_bytes > limits.Bytes) throw Refuse("The archive", "unpacks to more than is allowed");
            file.Write(_buffer, 0, count);
            progress?.Report(_bytes);
        }
        // Once the record names this folder, a power cut may not leave holes in it.
        file.Flush(flushToDisk: true);
        _files.Add(inside);
    }

    private static FileStreamOptions Options(bool program)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        // Normal permissions, less what the person's own settings take away. Nothing else from the archive counts.
        const UnixFileMode Read = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        const UnixFileMode Run = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = program ? Read | Run : Read;
        return options;
    }

    private string Check(string name)
    {
        stop.ThrowIfCancellationRequested();
        if (++_entries > limits.Entries) throw TooMany();
        return SafePath.InArchive(name)?.ToString() ?? throw Refuse(name, "isn't a safe path");
    }

    /// <summary>One place holds one file, whatever its capitals. A folder may come more than once, but never where a file is.</summary>
    private void Note(string name, string path, bool isFile)
    {
        if (_seen.TryGetValue(path, out var wasFile) && (isFile || wasFile)) throw Refuse(name, "is there twice");
        _seen[path] = isFile;
        for (var end = path.LastIndexOf('/'); end > 0; end = path.LastIndexOf('/', end - 1))
        {
            if (_seen.TryAdd(path[..end], false)) continue;
            if (_seen[path[..end]]) throw Refuse(name, "is inside a file");
            break;
        }
    }

    private string? InProduct(string path)
    {
        if (wanted.Folder is null) return path;
        return path.StartsWith(wanted.Folder + "/", StringComparison.Ordinal) ? path[(wanted.Folder.Length + 1)..] : null;
    }
}
