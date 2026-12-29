using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

// The Control Room (Settings) is the only in-launcher screen
// left; all applets were removed (Kenneth, 2026-12-28).
public sealed class AppletRegistryTests
{
    [Fact]
    public void GetRequired_ReturnsRegisteredSettings()
    {
        var settingsApplet = new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room"));
        var registry = new AppletRegistry(new IApplet[] { settingsApplet });

        Assert.Same(settingsApplet, registry.GetRequired(AppletId.Settings));
    }

    [Fact]
    public void Constructor_WhenDuplicateIds_ThrowsInvalidOperationException()
    {
        var first = new TestApplet(new AppletDescriptor(AppletId.Settings, "One"));
        var second = new TestApplet(new AppletDescriptor(AppletId.Settings, "Two"));

        Assert.Throws<InvalidOperationException>(
            () => new AppletRegistry(new IApplet[] { first, second }));
    }

    [Fact]
    public void GetRequired_WhenMissingId_ThrowsKeyNotFoundException()
    {
        var registry = new AppletRegistry(Array.Empty<IApplet>());

        Assert.Throws<KeyNotFoundException>(() => registry.GetRequired(AppletId.Settings));
    }

    [Fact]
    public void GetDescriptorsInRegistrationOrder_ReturnsRegisteredDescriptorLabels()
    {
        var settingsApplet = new TestApplet(
            new AppletDescriptor(
                id: AppletId.Settings,
                label: "The Control Room",
                screenHintText: "The Control Room.",
                helpText: "Settings help."));
        var registry = new AppletRegistry(new IApplet[] { settingsApplet });

        var labels = registry.GetDescriptorsInRegistrationOrder().Select(descriptor => descriptor.Label).ToArray();

        Assert.Equal(new[] { "The Control Room" }, labels);
    }

    private sealed class TestApplet : IApplet
    {
        public TestApplet(AppletDescriptor descriptor) => Descriptor = descriptor;
        public AppletDescriptor Descriptor { get; }
        public void Enter() { }
        public void RestoreFocus() { }
        public bool CanLeave() => true;
        public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers) => false;
    }
}
