using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

namespace Vapor.Machine.Tests;

/// <summary>One thing in an archive. For a link, the text is where it leads.</summary>
internal sealed record Entry(string Name, string Text = "x", TarEntryType Type = TarEntryType.RegularFile, int Mode = 420);

/// <summary>Makes archives, bad ones too.</summary>
internal static class Packer
{
    internal static string Zip(string folder, params Entry[] entries)
    {
        var path = Path.Combine(folder, "a.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var item in entries)
        {
            var entry = zip.CreateEntry(item.Name);
            var kind = item.Type switch
            {
                TarEntryType.SymbolicLink => 0xA000,
                TarEntryType.Directory => 0x4000,
                TarEntryType.CharacterDevice => 0x2000,
                _ => 0x8000,
            };
            entry.ExternalAttributes = (kind | item.Mode) << 16;
            if (item.Type == TarEntryType.Directory) continue;
            using var stream = entry.Open();
            stream.Write(Encoding.UTF8.GetBytes(item.Text));
        }
        return path;
    }

    internal static string Tar(string folder, params Entry[] entries)
    {
        var path = Path.Combine(folder, "a.tar.gz");
        using var gzip = new GZipStream(File.Create(path), CompressionLevel.Fastest);
        using var tar = new TarWriter(gzip);
        foreach (var item in entries)
        {
            var entry = new PaxTarEntry(item.Type, item.Name) { Mode = (UnixFileMode)item.Mode };
            if (item.Type == TarEntryType.RegularFile) entry.DataStream = new MemoryStream(Encoding.UTF8.GetBytes(item.Text));
            if (item.Type is TarEntryType.SymbolicLink or TarEntryType.HardLink) entry.LinkName = item.Text;
            tar.WriteEntry(entry);
        }
        return path;
    }

    internal static void AddWindowsLink(string path)
    {
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
            zip.CreateEntry("other").ExternalAttributes = (int)FileAttributes.ReparsePoint;
    }

    /// <summary>Changes the size in the list at the end of the zip, 24 bytes after its mark.</summary>
    internal static void ClaimTenBytes(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var list = bytes.AsSpan().LastIndexOf("PK\u0001\u0002"u8);
        BitConverter.TryWriteBytes(bytes.AsSpan(list + 24), 10);
        File.WriteAllBytes(path, bytes);
    }
}
