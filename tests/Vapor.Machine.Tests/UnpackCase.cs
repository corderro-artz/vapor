using Vapor.Machine.Unpacking;

namespace Vapor.Machine.Tests;

/// <summary>A folder with an archive in it, and the place that it goes to.</summary>
public abstract class UnpackCase : IDisposable
{
    protected DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory("vapor-test-");

    private protected string Target => Path.Combine(Root.FullName, "in", "new");

    public void Dispose()
    {
        Root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }

    private protected string Zip(params Entry[] entries) => Packer.Zip(Root.FullName, entries);

    private protected string Tar(params Entry[] entries) => Packer.Tar(Root.FullName, entries);

    private protected string Pack(bool zip, params Entry[] entries) => zip ? Zip(entries) : Tar(entries);

    private protected IReadOnlySet<string> Unpack(string archive, string? folder = null, string[]? programs = null, Limits? limits = null) =>
        Unpacker.Unpack(archive, Target, new(folder, programs ?? []), limits ?? new(), null, TestContext.Current.CancellationToken);
}
