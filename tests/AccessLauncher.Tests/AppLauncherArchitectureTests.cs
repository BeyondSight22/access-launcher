using System.Linq;

namespace AccessLauncher.Tests;

public class AppLauncherArchitectureTests
{
    [Fact]
    public void AppLauncherAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(AppLauncherModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
