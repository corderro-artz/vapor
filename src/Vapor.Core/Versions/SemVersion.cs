using System.Text.RegularExpressions;

namespace Vapor.Core.Versions;

/// <summary>Format 1 has neither build metadata nor a leading v. Its numbers need no fixed machine width.</summary>
public readonly partial record struct SemVersion : IComparable<SemVersion>
{
    private readonly string? _value;

    private SemVersion(string value) => _value = value;

    private string Value => _value ?? throw new InvalidOperationException("An uninitialized version has no value.");

    public bool IsPrerelease => Value.Contains('-', StringComparison.Ordinal);

    [GeneratedRegex(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-(0|[1-9][0-9]*|[0-9]*[a-z-][0-9a-z-]*)(\.(0|[1-9][0-9]*|[0-9]*[a-z-][0-9a-z-]*))*)?\z")]
    private static partial Regex Pattern { get; }

    public static SemVersion? Parse(string? text) =>
        text is { Length: <= 64 } && Pattern.IsMatch(text) ? new SemVersion(text) : null;

    public override string ToString() => Value;

    public int CompareTo(SemVersion other)
    {
        var left = Value.Split('-', 2);
        var right = other.Value.Split('-', 2);
        var order = CompareParts(left[0], right[0]);
        if (order != 0) return order;
        if (left.Length != right.Length) return right.Length.CompareTo(left.Length);
        return left.Length == 1 ? 0 : CompareParts(left[1], right[1]);
    }

    private static int CompareParts(string left, string right)
    {
        var a = left.Split('.');
        var b = right.Split('.');
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            var order = ComparePart(a[i], b[i]);
            if (order != 0) return order;
        }
        return a.Length.CompareTo(b.Length);
    }

    private static int ComparePart(string left, string right)
    {
        var a = left.All(char.IsAsciiDigit);
        var b = right.All(char.IsAsciiDigit);
        if (a != b) return b.CompareTo(a);
        if (a && left.Length != right.Length) return left.Length.CompareTo(right.Length);
        return string.CompareOrdinal(left, right);
    }

    public static bool operator <(SemVersion left, SemVersion right) => left.CompareTo(right) < 0;
    public static bool operator >(SemVersion left, SemVersion right) => left.CompareTo(right) > 0;
    public static bool operator <=(SemVersion left, SemVersion right) => left.CompareTo(right) <= 0;
    public static bool operator >=(SemVersion left, SemVersion right) => left.CompareTo(right) >= 0;
}
