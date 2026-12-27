using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace AccessLauncher.Tests;

public class ArchitectureDependencyTests
{
    [Fact]
    public void CoreAssembly_DoesNotDependOnShellHostOrApplets()
    {
        var references = GetReferencedAssemblyNames(typeof(AppSettings).Assembly);

        Assert.DoesNotContain("AccessLauncher", references);
        Assert.DoesNotContain("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Notes", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Browser", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Mail", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Tools", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Settings", references);
    }

    [Fact]
    public void ShellAssembly_DoesNotDependOnHostOrApplets()
    {
        var references = GetReferencedAssemblyNames(typeof(ScreenRouter).Assembly);

        Assert.DoesNotContain("AccessLauncher", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Notes", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Settings", references);
    }

    [Fact]
    public void SettingsAppletAssembly_DependsOnCoreAndShellButNotHost()
    {
        var references = GetReferencedAssemblyNames(typeof(SettingsModule).Assembly);

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Notes", references);
    }

    [Fact]
    public void HostAssembly_DependenciesIncludeCoreShellAndSettingsButNotRemovedApplets()
    {
        var references = GetReferencedAssemblyNames(typeof(MainWindow).Assembly);

        Assert.Contains("AccessLauncher.Core", references);
        Assert.Contains("AccessLauncher.Shell", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Notes", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Browser", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Mail", references);
        Assert.DoesNotContain("AccessLauncher.Applets.Tools", references);
        Assert.Contains("AccessLauncher.Applets.Settings", references);
    }

    [Fact]
    public void ShellAssembly_GrantsInternalsOnlyToHostAndTests()
    {
        var grants = GetInternalsVisibleToTargets(typeof(ScreenRouter).Assembly);

        Assert.Contains("AccessLauncher", grants);
        Assert.Contains("AccessLauncher.Tests", grants);
        Assert.DoesNotContain("AccessLauncher.Applets.Notes", grants);
        Assert.Contains("AccessLauncher.Applets.Settings", grants);
    }

    [Fact]
    public void ShellAssembly_PublicSurfaceIsLimitedToAppletContracts()
    {
        var publicTypes = typeof(ScreenRouter).Assembly
            .GetTypes()
            .Where(type => type.IsPublic)
            .Select(type => type.Name)
            .OrderBy(name => name)
            .ToArray();

        var expectedPublicTypes = new[]
        {
            nameof(AppletCategory),
            nameof(AppletDescriptor),
            nameof(AppletId),
            nameof(AppletRegistrationContext),
            nameof(AppletSettingOption),
            nameof(AppletSettingsDialog),
            nameof(IApplet),
            nameof(IAppletRegistration),
            nameof(ShellViewAdapter),
            nameof(SpeechService),
        };

        Assert.Equal(expectedPublicTypes, publicTypes);
    }

    private static IReadOnlyCollection<string> GetReferencedAssemblyNames(Assembly assembly)
    {
        return assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToArray();
    }

    private static IReadOnlyCollection<string> GetInternalsVisibleToTargets(Assembly assembly)
    {
        return assembly
            .GetCustomAttributes<InternalsVisibleToAttribute>()
            .Select(attribute => attribute.AssemblyName)
            .ToArray();
    }
}
