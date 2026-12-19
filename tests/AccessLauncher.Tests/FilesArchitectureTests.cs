using System.Linq;

namespace AccessLauncher.Tests;

public class FilesArchitectureTests
{
    [Fact]
    public void FilesAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(FilesModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
