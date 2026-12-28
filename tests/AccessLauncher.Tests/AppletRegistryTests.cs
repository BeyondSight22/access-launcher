using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class AppletRegistryTests
{
    [Fact]
    public void GetRequired_ReturnsRegisteredApplet()
    {
        var filesApplet = new TestApplet(AppletId.Files);
        var settingsApplet = new TestApplet(AppletId.Settings);
        var registry = new AppletRegistry(new IApplet[] { filesApplet, settingsApplet });

        var resolved = registry.GetRequired(AppletId.Settings);

        Assert.Same(settingsApplet, resolved);
    }

    [Fact]
    public void Constructor_WhenDuplicateIds_ThrowsInvalidOperationException()
    {
        var firstFilesApplet = new TestApplet(AppletId.Files);
        var secondFilesApplet = new TestApplet(AppletId.Files);

        Assert.Throws<InvalidOperationException>(
            () => new AppletRegistry(new IApplet[] { firstFilesApplet, secondFilesApplet }));
    }

    [Fact]
    public void GetRequired_WhenMissingId_ThrowsKeyNotFoundException()
    {
        var filesApplet = new TestApplet(AppletId.Files);
        var registry = new AppletRegistry(new IApplet[] { filesApplet });

        Assert.Throws<KeyNotFoundException>(() => registry.GetRequired(AppletId.Settings));
    }

    [Fact]
    public void GetDescriptorsInRegistrationOrder_ReturnsRegisteredDescriptorLabels()
    {
        var filesApplet = new TestApplet(
            new AppletDescriptor(
                id: AppletId.Files,
                label: "My Filing Cabinet label",
                screenHintText: "My Filing Cabinet.",
                helpText: "My Filing Cabinet help."));
        var settingsApplet = new TestApplet(
            new AppletDescriptor(
                id: AppletId.Settings,
                label: "Settings label",
                screenHintText: "Settings.",
                helpText: "Settings help."));
        var registry = new AppletRegistry(new IApplet[] { filesApplet, settingsApplet });

        var labels = registry.GetDescriptorsInRegistrationOrder().Select(descriptor => descriptor.Label).ToArray();

        Assert.Equal(new[] { "My Filing Cabinet label", "Settings label" }, labels);
    }

    private sealed class TestApplet : IApplet
    {
        public TestApplet(AppletId id)
        {
            Descriptor = new AppletDescriptor(id, id.ToString());
        }

        public TestApplet(AppletDescriptor descriptor)
        {
            Descriptor = descriptor;
        }

        public AppletDescriptor Descriptor { get; }

        public void Enter()
        {
        }

        public void RestoreFocus()
        {
        }

        public bool CanLeave()
        {
            return true;
        }

        public bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers)
        {
            return false;
        }
    }
}
