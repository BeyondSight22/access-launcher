using System.Linq;

namespace AccessLauncher.Tests;

public class SystemMonitorArchitectureTests
{
    [Fact]
    public void SystemMonitorAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(SystemMonitorModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
