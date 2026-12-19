using System.Linq;

namespace AccessLauncher.Tests;

public class MidiPlayerArchitectureTests
{
    [Fact]
    public void MidiPlayerAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(MidiPlayerModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
