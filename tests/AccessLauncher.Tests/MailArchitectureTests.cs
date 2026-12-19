using System.Linq;

namespace AccessLauncher.Tests;

public class MailArchitectureTests
{
    [Fact]
    public void MailAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(MailModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
