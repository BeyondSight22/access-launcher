using System.Linq;

namespace AccessLauncher.Tests;

public class CalculatorArchitectureTests
{
    [Fact]
    public void CalculatorAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(CalculatorModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
