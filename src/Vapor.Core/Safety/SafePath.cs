using System.Text.RegularExpressions;

namespace Vapor.Core.Safety;

public readonly partial record struct SafePath
{
    private readonly string? _value;
    private SafePath(string value) => _value = value;

    [GeneratedRegex(@"^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³])(\.|\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Device { get; }

    internal static bool IsDevice(string name) => Device.IsMatch(name);

    public static SafePath? Parse(string? value)
    {
        if (value is null || !SafeText.Allowed(value, 200) || !IsRelative(value)) return null;
        return new(value);
    }

    /// <summary>The path of an entry in an archive. Some Windows programs write \ there, and a folder may end in a slash.</summary>
    public static SafePath? InArchive(string name)
    {
        var path = name.Replace('\\', '/');
        if (path.EndsWith('/')) path = path[..^1];
        return IsRelative(path) && path.Split('/').All(part => part.Length <= 255) ? new(path) : null;
    }

    public static bool IsRelative(string value)
    {
        if (value.IndexOfAny(['\\', ':', '*', '?', '"', '<', '>', '|']) >= 0) return false;
        return value.Split('/').All(part => part.Length != 0 && !part.EndsWith('.') && !part.EndsWith(' ')
            && !IsDevice(part) && SafeText.Allowed(part, int.MaxValue));
    }

    internal bool Contains(SafePath other) =>
        string.Equals(ToString(), other.ToString(), StringComparison.OrdinalIgnoreCase)
        || other.ToString().StartsWith(ToString() + "/", StringComparison.OrdinalIgnoreCase);

    public override string ToString() => _value ?? throw new InvalidOperationException("Missing path.");
}
