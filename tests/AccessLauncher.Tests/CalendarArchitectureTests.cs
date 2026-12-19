using System.Linq;

namespace AccessLauncher.Tests;

public class CalendarArchitectureTests
{
    [Fact]
    public void CalendarAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(CalendarModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
