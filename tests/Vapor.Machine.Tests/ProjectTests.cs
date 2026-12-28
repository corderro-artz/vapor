using Vapor.Tests;

namespace Vapor.Machine.Tests;

public sealed class ProjectTests
{
    [Fact]
    public void MachineRefersToCoreAlone() => Assert.Equal(["Vapor.Core"], Repository.References("Vapor.Machine", "ProjectReference"));
}
