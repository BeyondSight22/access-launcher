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

        // No direct Core types are used by this applet, so
        // the compiler may omit that assembly reference.
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
