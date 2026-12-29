namespace Vapor.Machine.Systems;

/// <summary>PATH as Windows writes it: folders with a semicolon between them, which may name variables.</summary>
internal static class PathList
{
    private const char Between = ';';

    internal static bool Has(string value, string folder) => value.Split(Between).Any(entry => IsSame(entry, folder));

    internal static string Add(string value, string folder) =>
        Has(value, folder) ? value : value.Length == 0 ? folder : $"{value.TrimEnd(Between)}{Between}{folder}";

    internal static string Remove(string value, string folder) =>
        string.Join(Between, value.Split(Between).Where(entry => !IsSame(entry, folder)));

    private static bool IsSame(string entry, string folder) => string.Equals(
        Environment.ExpandEnvironmentVariables(entry.Trim('"')).TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
}
