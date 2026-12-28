using Vapor.Core.Catalog;
using Vapor.Core.Plans;
using Vapor.Tests;

namespace Vapor.Cli.Tests;

internal static class Sample
{
    internal static Catalog Read()
    {
        var root = Repository.PathOf("tests/contract/good");
        var files = Directory.EnumerateFiles(root, "*.json", SearchOption.AllDirectories).ToDictionary(
            p => Path.GetRelativePath(root, p).Replace('\\', '/'), File.ReadAllBytes, StringComparer.Ordinal);
        return CatalogReader.Read(files) is Catalog catalog ? catalog : throw new InvalidDataException();
    }

    internal static InstallPlan PlanFor(InstallRequest request) =>
        InstallRules.Choose(request, null) is Choice choice && choice is NewApp app
        && InstallRules.Plan(request, app, new([], [], null, true, true)) is InstallPlan plan ? plan : throw new InvalidOperationException();
}
