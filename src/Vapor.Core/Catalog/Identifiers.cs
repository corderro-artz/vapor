using System.Text.RegularExpressions;

namespace Vapor.Core.Catalog;

public readonly partial record struct ProductId
{
    private readonly string? _value;
    private ProductId(string value) => _value = value;

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\z")]
    private static partial Regex Pattern { get; }

    public static ProductId? Parse(string? value) =>
        value is { Length: <= 40 } && Pattern.IsMatch(value) ? new ProductId(value) : null;

    public override string ToString() => _value ?? throw new InvalidOperationException("Missing product id.");
}

public readonly partial record struct Sha256
{
    private readonly string? _value;
    private Sha256(string value) => _value = value;

    [GeneratedRegex(@"^[0-9a-f]{64}\z")]
    private static partial Regex Pattern { get; }

    /// <summary>For vapor put in place by hand, where nobody saw the download it came from.</summary>
    public static Sha256 Unknown { get; } = new(new string('0', 64));

    public static Sha256? Parse(string? value) =>
        value is not null && Pattern.IsMatch(value) ? new Sha256(value) : null;

    public override string ToString() => _value ?? throw new InvalidOperationException("Missing SHA-256.");
}
