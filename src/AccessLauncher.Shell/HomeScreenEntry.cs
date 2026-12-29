using System;
using System.Collections.Generic;

namespace AccessLauncher;

internal enum HomeScreenEntryId
{
    Applet,
    Utilities,
    Exit,
    Submenu,
    SmallApp,
    ExternalApp,
    ChoiceApp,
    Placeholder,
    AnnounceDateTime,
    SystemScan
}

internal sealed class HomeScreenEntry
{
    private readonly string _label;
    private readonly Func<string?>? _labelProvider;
    private readonly Func<bool>? _builtInChoiceProvider;

    private HomeScreenEntry(HomeScreenEntryId id, string label, AppletId? appletId, IReadOnlyList<HomeScreenEntry>? children = null, string? announcementText = null, string? smallAppName = null, ChoiceAppCategory? choiceCategory = null, string? description = null, Func<string?>? labelProvider = null,
        Func<bool>? builtInChoiceProvider = null)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Home screen label cannot be empty.", nameof(label));
        }

        if (id == HomeScreenEntryId.Applet && !appletId.HasValue)
        {
            throw new ArgumentException("Applet menu entry must include an applet id.", nameof(appletId));
        }

        if (id != HomeScreenEntryId.Applet && appletId.HasValue)
        {
            throw new ArgumentException("Only applet menu entries can include an applet id.", nameof(appletId));
        }

        Id = id;
        _label = label;
        _labelProvider = labelProvider;
        AppletId = appletId;
        Children = children ?? Array.Empty<HomeScreenEntry>();
        AnnouncementText = announcementText;
        SmallAppName = smallAppName;
        ChoiceCategory = choiceCategory;
        Description = description;
        _builtInChoiceProvider = builtInChoiceProvider;
    }

    public static HomeScreenEntry ForApplet(AppletDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return new HomeScreenEntry(HomeScreenEntryId.Applet, descriptor.Label, descriptor.Id);
    }

    public static HomeScreenEntry ForApplet(AppletDescriptor descriptor, string label)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return new HomeScreenEntry(HomeScreenEntryId.Applet, label, descriptor.Id);
    }

    // A menu item from Kenneth's Access Launcher direction whose applet
    // has not been built yet. Activating it announces that plainly.
    public static HomeScreenEntry Placeholder(string label)
    {
        return new HomeScreenEntry(HomeScreenEntryId.Placeholder, label, appletId: null);
    }

    // A menu item Kenneth has asked to keep locked for now.
    public static HomeScreenEntry Locked(string label)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.Placeholder,
            label,
            appletId: null,
            announcementText: $"{label} is locked for now.");
    }

    public static HomeScreenEntry Submenu(string label, IReadOnlyList<HomeScreenEntry> children)
    {
        ArgumentNullException.ThrowIfNull(children);
        return new HomeScreenEntry(HomeScreenEntryId.Submenu, label, appletId: null, children: children);
    }

    public static HomeScreenEntry Utilities(string label = "Utilities")
    {
        return new HomeScreenEntry(HomeScreenEntryId.Utilities, label, appletId: null);
    }

    // A proven small Windows app (Calculator, My Memos, Calendar):
    // the applet is gone from the launcher, and this home entry
    // opens the installed small app instead.
    public static HomeScreenEntry ForSmallApp(string name, string? description = null)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.SmallApp, name, appletId: null,
            smallAppName: name, description: description);
    }

    // The installed Windows Notepad replaces the built-in
    // Editor. No bundled or downloaded substitute is used.
    public static HomeScreenEntry ExternalApp(string label)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.ExternalApp, label, appletId: null);
    }

    // Browser, Mail, and Word Processor open Kenneth's chosen
    // real Windows app; first use asks which one. Once chosen,
    // the entry is named for that app (Kenneth, 2026-12-28);
    // before a choice it keeps the generic category name.
    public static HomeScreenEntry ChoiceApp(
        ChoiceAppCategory category,
        Func<string?>? chosenLabel = null,
        string? description = null,
        Func<bool>? chosenIsBuiltIn = null)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.ChoiceApp,
            ChoiceAppCatalog.CategoryLabel(category),
            appletId: null,
            choiceCategory: category,
            description: description,
            labelProvider: chosenLabel,
            builtInChoiceProvider: chosenIsBuiltIn);
    }

    // Kenneth, 2026-12-28: Date and Time is not an applet.
    // It is a shortcut entry: Enter announces the current
    // date and time and stays on the Additional apps list.
    public static HomeScreenEntry DateAndTimeShortcut(
        string label = "Date and Time")
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.AnnounceDateTime, label, appletId: null);
    }

    // Dominic Wysokinski's idea (2026-12-29): System
    // Utilities, first item a system scan. Enter runs
    // Windows' SFC silently in the background and the
    // result is announced when it finishes; the entry
    // stays on the list, like Date and Time.
    public static HomeScreenEntry SystemScanEntry(string description)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.SystemScan, "System scan",
            appletId: null, description: description);
    }

    public static HomeScreenEntry Exit(string label = "Exit")
    {
        return new HomeScreenEntry(HomeScreenEntryId.Exit, label, appletId: null);
    }

    public HomeScreenEntryId Id { get; }

    public string Label =>
        _labelProvider?.Invoke() is { } provided &&
        !string.IsNullOrWhiteSpace(provided)
            ? provided
            : _label;

    public AppletId? AppletId { get; }

    public IReadOnlyList<HomeScreenEntry> Children { get; }

    public string? AnnouncementText { get; }

    public string? SmallAppName { get; }

    public ChoiceAppCategory? ChoiceCategory { get; }

    // True when this entry is one of Kenneth's own apps
    // made for the launcher. A choice entry counts only
    // when the chosen app is his built-in small app; an
    // outside choice (or no choice yet) is not, so its
    // audio icon waits 5 seconds (Kenneth, 2026-12-29).
    public bool IsBuiltIn =>
        Id != HomeScreenEntryId.ChoiceApp ||
        (_builtInChoiceProvider?.Invoke() ?? false);

    // What the app is really for, spoken with the entry so
    // Useful apps describe themselves (Kenneth, 2026-12-27).
    public string? Description { get; }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Description)
            ? Label
            : $"{Label}. {Description}";
    }
}
