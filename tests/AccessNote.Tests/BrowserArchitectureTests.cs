using System.Linq;

namespace AccessNote.Tests;

public class BrowserArchitectureTests
{
    [Fact]
    public void BrowserAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(BrowserModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessNote.Core", references);
        Assert.Contains("AccessNote.Shell", references);
        Assert.DoesNotContain("AccessNote", references);
    }
}
