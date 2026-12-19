using System.Linq;

namespace AccessLauncher.Tests;

public class ContactsArchitectureTests
{
    [Fact]
    public void ContactsAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(ContactsModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
