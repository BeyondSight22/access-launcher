using System.Linq;

namespace AccessLauncher.Tests;

public class DateTimeArchitectureTests
{
    [Fact]
    public void DateTimeAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(DateTimeModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
