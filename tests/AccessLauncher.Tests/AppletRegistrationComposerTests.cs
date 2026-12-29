using AccessLauncher;
using System.Windows.Input;

namespace AccessLauncher.Tests;

public sealed class AppletRegistrationComposerTests
{
    [Fact]
    public void CreateRegistry_ComposesTheControlRoom()
    {
        var settingsApplet = new TestApplet(new AppletDescriptor(AppletId.Settings, "The Control Room"));
        var registrations = new IAppletRegistration[]
        {
            new TestRegistration(settingsApplet),
        };

        var registry = AppletRegistrationComposer.CreateRegistry(registrations, CreateContext());

        Assert.Same(settingsApplet, registry.GetRequired(AppletId.Settings));
    }

    [Fact]
    public void CreateRegistry_WhenDuplicateAppletIds_Throws()
    {
        var registrations = new IAppletRegistration[]
        {
            new TestRegistration(new TestApplet(new AppletDescriptor(AppletId.Settings, "One"))),
            new TestRegistration(new TestApplet(new AppletDescriptor(AppletId.Settings, "Two"))),
        };

        Assert.Throws<InvalidOperationException>(
            () => AppletRegistrationComposer.CreateRegistry(registrations, CreateContext()));
    }

    private static AppletRegistrationContext CreateContext()
    {
        return new AppletRegistrationContext
        {
            ShellView = null!,
            AnnounceHint = _ => { },
            Dispatcher = null!,
        };
    }

    private sealed class TestRegistration : IAppletRegistration
    {
        private readonly IApplet _applet;

        public TestRegistration(IApplet applet)
        {
            _applet = applet;
        }

        public IApplet Create(AppletRegistrationContext context)
        {
            return _applet;
        }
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
