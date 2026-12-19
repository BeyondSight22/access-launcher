using System.Linq;

namespace AccessLauncher.Tests;

public class MediaPlayerArchitectureTests
{
    [Fact]
    public void MediaPlayerAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(MediaPlayerModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
