using System.Formats.Tar;
using System.IO.Compression;
using Vapor.Core;

namespace Vapor.Machine.Unpacking;

/// <summary>What an archive may unpack to.</summary>
public sealed record Limits(long Bytes = 4L * 1024 * 1024 * 1024, int Entries = 100_000);

/// <param name="Folder">The folder in the archive that holds the product, or null for all of it.</param>
/// <param name="Programs">Files that may be run whatever the archive says, as paths in the product.</param>
public sealed record Wanted(string? Folder, IReadOnlyCollection<string> Programs);

/// <summary>Takes a zip or a tar.gz apart, one checked entry at a time.</summary>
public static class Unpacker
{
    private const int UnixKind = 0xF000;
    private const int UnixFile = 0x8000;
    private const int UnixFolder = 0x4000;
    private const UnixFileMode Run = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    /// <summary>
    /// Makes the folder, which must not exist yet, and gives back the files in it. If it fails, the caller deletes the folder.
    /// </summary>
    public static IReadOnlySet<string> Unpack(string archive, string folder, Wanted wanted, Limits limits,
        IProgress<long>? progress, CancellationToken stop)
    {
        if (Path.Exists(folder)) throw new IOException($"{folder} is already there.");
        Directory.CreateDirectory(folder);
        var place = new Place(folder, wanted, limits, progress, stop);
        try
        {
            using var stream = File.OpenRead(archive);
            if (IsZip(stream)) Zip(stream, place, limits);
            else Tar(stream, place, limits);
        }
        // The hash was right, so a file that can't be read to its end was made that way.
        catch (Exception error) when (error is InvalidDataException or EndOfStreamException)
        {
            throw new ProblemException(Problem.BadArchive, error);
        }
        return place.Files;
    }

    private static bool IsZip(FileStream stream)
    {
        var start = new byte[2];
        stream.ReadExactly(start);
        stream.Position = 0;
        return start is [(byte)'P', (byte)'K'];
    }

    private static void Zip(FileStream stream, Place place, Limits limits)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        // The list is at the end of the file, so the count is known before anything is written.
        if (zip.Entries.Count > limits.Entries) throw Place.TooMany();
        foreach (var entry in zip.Entries)
        {
            var name = entry.FullName;
            var mode = entry.ExternalAttributes >>> 16;
            var isFolder = name.EndsWith('/') || name.EndsWith('\\');
            var kind = mode & UnixKind;
            if ((entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0
                || (kind != 0 && kind != (isFolder ? UnixFolder : UnixFile)))
                throw Place.Refuse(name, "is a link or a device");
            if (isFolder) place.AddFolder(name);
            else place.AddFile(name, entry.Open, (mode & (int)Run) != 0);
        }
    }

    private static void Tar(FileStream stream, Place place, Limits limits)
    {
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        // Names and other notes between the files count as well: 4 KB for each entry is plenty.
        using var counted = new CountedStream(gzip, limits.Bytes + (limits.Entries * 4096L));
        using var tar = new TarReader(counted);
        while (tar.GetNextEntry() is { } entry)
        {
            switch (entry.EntryType)
            {
                case TarEntryType.GlobalExtendedAttributes:
                    break;
                case TarEntryType.Directory:
                    place.AddFolder(entry.Name);
                    break;
                case TarEntryType.RegularFile or TarEntryType.V7RegularFile:
                    place.AddFile(entry.Name, () => entry.DataStream ?? Stream.Null, (entry.Mode & Run) != 0);
                    break;
                default:
                    throw Place.Refuse(entry.Name, "is a link or a device");
            }
        }
    }
}
