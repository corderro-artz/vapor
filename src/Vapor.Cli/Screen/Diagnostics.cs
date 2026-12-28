using Vapor.Core.Safety;
using Vapor.Machine.Sources;

namespace Vapor.Cli.Screen;

internal static class Diagnostics
{
    internal static void Write(CatalogSnapshot snapshot)
    {
        if (snapshot.Warning is { } error) Console.Error.WriteLine(error.Message);
        if (snapshot.Age is { } age)
            Console.Error.WriteLine(FormattableString.Invariant($"Saved catalog, last checked {Math.Max(0, (long)age.TotalSeconds)} seconds ago."));
        foreach (var notice in snapshot.Catalog.Notices)
        {
            var program = notice.Program is null ? "" : $" ({notice.Program})";
            Console.Error.WriteLine(SafeText.Display($"{notice.Path}{program}: {notice.Problem.Message}"));
        }
    }
}
