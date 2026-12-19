using System.Linq;

namespace AccessLauncher.Tests;

public class ChatArchitectureTests
{
    [Fact]
    public void ChatAppletAssembly_DoesNotDependOnHost()
    {
        var references = typeof(ChatModule)
            .Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .ToArray();

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
    }
}
