using System.Linq;

namespace AccessLauncher.Tests;

public class ContactsArchitectureTests
{
    [Fact]
    public void ContactsSmallAppCode_DoesNotDependOnHost()
    {
        var references = typeof(ContactsModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.DoesNotContain("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
