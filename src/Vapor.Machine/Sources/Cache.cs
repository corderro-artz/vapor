using System.Security.Cryptography;
using System.Text;
using Vapor.Core.Catalog;

namespace Vapor.Machine.Sources;

internal sealed record Saved(DateTimeOffset Checked, string Tag, byte[] Archive, Catalog Catalog);

internal sealed class Cache(string folder, Uri address)
{
    private readonly string _path = Path.Combine(folder, Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(address.AbsoluteUri))) + ".catalog");

    internal Saved? Load()
    {
        try
        {
            using var reader = new BinaryReader(File.OpenRead(_path));
            if (reader.BaseStream.Length > Archive.MaxBytes + 65536) return null;
            var time = DateTimeOffset.FromUnixTimeSeconds(reader.ReadInt64());
            var tag = reader.ReadString();
            var bytes = reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position));
            return CatalogReader.Read(Archive.Read(bytes)) is Catalog catalog ? new(time, tag, bytes, catalog) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
            or ArgumentException or FormatException)
        {
            return null;
        }
    }

    internal void Save(Saved saved)
    {
        Directory.CreateDirectory(folder);
        var temporary = _path + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var writer = new BinaryWriter(new FileStream(temporary, FileMode.CreateNew, FileAccess.Write)))
            {
                writer.Write(saved.Checked.ToUnixTimeSeconds());
                writer.Write(saved.Tag);
                writer.Write(saved.Archive);
            }
            File.Move(temporary, _path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
