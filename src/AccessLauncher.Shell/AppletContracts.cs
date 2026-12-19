using System;
using System.Windows.Input;

namespace AccessLauncher;

public enum AppletId
{
    Notes,
    Settings,
    DateTime,
    Calculator,
    SystemMonitor,
    MediaPlayer,
    MidiPlayer,
    AppLauncher,
    Contacts,
    Calendar,
    Files,
    Browser,
    VoiceRecorder,
    Chat,
    Mail,
    Tools,
    BrailleDisplayMode
}

public enum AppletCategory
{
    TopLevel,
    Utility
}

public sealed class AppletDescriptor
{
    public AppletDescriptor(AppletId id, string label)
        : this(
            id: id,
            label: label,
            screenHintText: $"{label}.",
            helpText: "Help is not available.")
    {
    }

    public AppletDescriptor(
        AppletId id,
        string label,
        string screenHintText,
        string helpText,
        StartScreenOption? startScreenOption = null,
        AppletCategory category = AppletCategory.TopLevel)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Applet label cannot be empty.", nameof(label));
        }

        if (string.IsNullOrWhiteSpace(screenHintText))
        {
            throw new ArgumentException("Applet screen hint cannot be empty.", nameof(screenHintText));
        }

        if (string.IsNullOrWhiteSpace(helpText))
        {
            throw new ArgumentException("Applet help text cannot be empty.", nameof(helpText));
        }

        Id = id;
        Label = label;
        ScreenHintText = screenHintText;
        HelpText = helpText;
        StartScreenOption = startScreenOption;
        Category = category;
    }

    public AppletId Id { get; }

    public string Label { get; }

    public string ScreenHintText { get; }

    public string HelpText { get; }

    public StartScreenOption? StartScreenOption { get; }

    public AppletCategory Category { get; }
}

public interface IApplet
{
    AppletDescriptor Descriptor { get; }

    void Enter();

    void RestoreFocus();

    bool CanLeave();

    bool HandleInput(KeyEventArgs e, Key key, ModifierKeys modifiers);
}
