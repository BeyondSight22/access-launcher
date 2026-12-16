using System.Linq;

namespace AccessNote.Tests;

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

        Assert.Contains("AccessNote.Core", references);
        Assert.Contains("AccessNote.Shell", references);
        Assert.DoesNotContain("AccessNote", references);
    }
}
