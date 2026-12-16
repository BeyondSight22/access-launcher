using System.Linq;

namespace AccessNote.Tests;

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

        Assert.Contains("AccessNote.Core", references);
        Assert.Contains("AccessNote.Shell", references);
        Assert.DoesNotContain("AccessNote", references);
    }
}
