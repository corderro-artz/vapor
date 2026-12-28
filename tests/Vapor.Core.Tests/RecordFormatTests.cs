using System.Text;
using Vapor.Core.Plans;

namespace Vapor.Core.Tests;

public sealed class RecordFormatTests
{
    private const string Good = """
        {
          "format": 1,
          "source": "vaporsoft",
          "product": "nfty",
          "kind": "app",
          "current": {
            "version": "2.13.0",
            "sha256": "b39b0e4e4dae73479927ab4b7e0893cbc0e28786dd3f170861d2ec95c1913425",
            "platform": "win-x64"
          },
          "previous": {
            "version": "2.12.0",
            "sha256": "b39b0e4e4dae73479927ab4b7e0893cbc0e28786dd3f170861d2ec95c1913425",
            "platform": "win-x64",
            "commands": {
              "nfty": "cli/Nfty"
            },
            "shortcuts": {
              "nfty": "Nfty"
            },
            "keep": [
              ".old"
            ]
          },
          "skip": "2.14.0",
          "commands": {
            "nfty": "cli/Nfty.Cli"
          },
          "shortcuts": {
            "nfty": "Nfty.Desktop"
          },
          "keep": [
            ".nfty"
          ]
        }
        """;

    private static Answer<InstalledProduct> Read(string text) => RecordFormat.Read(Encoding.UTF8.GetBytes(text));

    [Fact]
    public void WritesWhatItRead()
    {
        var product = Read(Good) is InstalledProduct read ? read : throw new InvalidDataException();
        Assert.Equal("vaporsoft/nfty", product.FullName);
        Assert.Equal(Good.ReplaceLineEndings("\n"), Encoding.UTF8.GetString(RecordFormat.Write(product)).ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("\"cli/Nfty.Cli\"", "\"../../other\"")]
    [InlineData("\".nfty\"", "\"..\"")]
    [InlineData("\"2.13.0\"", "\"..\"")]
    [InlineData("\"vaporsoft\"", "\"../x\"")]
    [InlineData("\"app\"", "\"font\"")]
    [InlineData("\"skip\"", "\"unknown\"")]
    [InlineData("\"2.14.0\"", "\"later\"")]
    [InlineData("\"cli/Nfty\"", "\"/bin/sh\"")]
    [InlineData("\".old\"", "\"..\"")]
    [InlineData("win-x64", "amiga")]
    [InlineData("}", "")]
    public void AnythingElseIsDamaged(string part, string other) =>
        Assert.True(Read(Good.Replace(part, other, StringComparison.Ordinal)) is Problem problem && problem == Problem.DamagedRecord);

    [Fact]
    public void ANewerFormatIsNotCalledDamaged() =>
        Assert.True(Read(Good.Replace("\"format\": 1", "\"format\": 2", StringComparison.Ordinal)) is Problem problem && problem == Problem.NewerFormat);
}
