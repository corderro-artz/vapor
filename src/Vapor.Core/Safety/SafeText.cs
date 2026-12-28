using System.Text;

namespace Vapor.Core.Safety;

public static class SafeText
{
    // Lengths in the schemas count Unicode code points. A terminal must never receive control or direction marks.
    public static bool Valid(string value, int limit) =>
        value.Length != 0 && !Space(value[0]) && !Space(value[^1]) && Allowed(value, limit);

    internal static bool Allowed(string value, int limit)
    {
        var count = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            if (++count > limit || Forbidden(rune)) return false;
        }
        return count > 0;
    }

    private static bool Space(char c) => char.IsWhiteSpace(c) || c == '\ufeff';

    private static bool Forbidden(Rune rune) => rune.Value is <= 0x1f or >= 0x7f and <= 0x9f or 0x61c
        or >= 0x200b and <= 0x200f or >= 0x2028 and <= 0x202e or >= 0x2066 and <= 0x2069 or 0xfeff;

    // Paths, server diagnostics and command arguments can arrive before the catalog has been checked.
    public static string Display(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var rune in value.EnumerateRunes())
            result.Append(Forbidden(rune) ? "?" : rune.ToString());
        return result.ToString();
    }
}
