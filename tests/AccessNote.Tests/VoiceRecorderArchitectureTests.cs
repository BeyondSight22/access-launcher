using System.Linq;

namespace AccessNote.Tests;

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

        Assert.Contains("AccessNote.Core", references);
        Assert.Contains("AccessNote.Shell", references);
        Assert.DoesNotContain("AccessNote", references);
    }
}
