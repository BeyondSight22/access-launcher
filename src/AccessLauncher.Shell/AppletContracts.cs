using System;
using System.Windows.Input;

namespace AccessLauncher;

// The only in-launcher screen left (Kenneth, 2026-12-28: all
// applets removed from the launcher; Settings stays because it
// is launcher-specific, as The Control Room). Every other app
// is its own small Windows app.
public enum AppletId
{
    Settings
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
        Category = category;
    }

    public AppletId Id { get; }

    public string Label { get; }

    public string ScreenHintText { get; }

    public string HelpText { get; }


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
