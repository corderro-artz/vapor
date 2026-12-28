using System.Reflection;
using System.Xml.Linq;

namespace Vapor.Tests;

/// <summary>The files of this repository, for tests that check the repository itself.</summary>
internal static class Repository
{
    private static readonly string s_root = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(data => data.Key == "RepositoryRoot").Value!;

    public static string PathOf(string path) => Path.Combine(s_root, path);

    public static string Read(string path) => File.ReadAllText(PathOf(path));

    /// <summary>The names of what a project refers to: other projects, or packages.</summary>
    public static IEnumerable<string> References(string project, string kind) =>
        XDocument.Parse(Read($"src/{project}/{project}.csproj"))
            .Descendants(kind)
            .Select(item => item.Attribute("Include")!.Value.Split('/')[^1].Replace(".csproj", "", StringComparison.Ordinal));
}
