using Spectre.Console;
using Vapor.Cli.Commands;

namespace Vapor.Cli.Screen;

internal sealed class ListScreen(IAnsiConsole console)
{
    private readonly Lines _lines = new(console);

    internal void Write(IReadOnlyList<Row> rows)
    {
        _lines.Headline(rows.Count == 0 ? "vapor  Nothing is installed yet" : "vapor  Installed products");
        _lines.Line();
        foreach (var row in rows) Write(row);
        if (rows.Count == 0) _lines.Line("  Type vapor to see what there is, and vapor install <product> to install it.");
    }

    private void Write(Row row)
    {
        var name = Lines.Short(row.Name);
        var version = $"{row.Version}";
        var kind = $"{row.Kind}".ToLowerInvariant();
        var note = Words(row, name);
        if (!_lines.Narrow && name.Length <= 15 && version.Length <= 14 && note.Length <= 40)
        {
            _lines.Line($"  {name,-16}{version,-15}{kind,-9}{note}".TrimEnd());
            return;
        }
        _lines.Line($"  {name} {version} {kind}".TrimEnd());
        if (note.Length != 0) _lines.Line("    " + note);
    }

    private static string Words(Row row, string name) => row.Note switch
    {
        null => "",
        "newer" => $"{row.Newest} is out",
        "rolled-back" => $"rolled back from {row.Newest}",
        "pulled" => $"pulled: {row.Pulled}",
        "product-gone" => "no longer in the catalog",
        "catalog-gone" => "its catalog is gone",
        "damaged-record" => $"damaged: vapor install {name}",
        "newer-format" => "only a newer vapor can read its record",
        "hash-changed" => "the catalog now names another file for it",
        _ => "its record can't be read",
    };
}
