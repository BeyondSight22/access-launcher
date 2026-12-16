using System.Linq;

namespace AccessNote.Tests;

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

        Assert.Contains("AccessNote.Core", references);
        Assert.Contains("AccessNote.Shell", references);
        Assert.DoesNotContain("AccessNote", references);
    }
}
