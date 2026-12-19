using System.Linq;

namespace AccessLauncher.Tests;

public class VoiceRecorderArchitectureTests
{
    [Fact]
    public void VoiceRecorderAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(VoiceRecorderModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
