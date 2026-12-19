using System.Linq;

namespace AccessLauncher.Tests;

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

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
