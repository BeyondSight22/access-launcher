using System;
using System.Collections.Generic;

namespace AccessLauncher;

internal enum HomeScreenEntryId
{
    Applet,
    Utilities,
    Exit,
    Submenu,
    DownloadSmallApps,
    SmallApp,
    Placeholder
}

internal sealed class HomeScreenEntry
{
    private HomeScreenEntry(HomeScreenEntryId id, string label, AppletId? appletId, IReadOnlyList<HomeScreenEntry>? children = null, string? announcementText = null, string? smallAppName = null)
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
        Label = label;
        AppletId = appletId;
        Children = children ?? Array.Empty<HomeScreenEntry>();
        AnnouncementText = announcementText;
        SmallAppName = smallAppName;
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

    // A menu item Kenneth has asked to keep locked for now, such as
    // Braille Practice Mode until PC Braille key input is figured out.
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

    // Kenneth's button: downloads and sets up all the small apps.
    public static HomeScreenEntry DownloadSmallApps(
        string label = "Download small apps")
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.DownloadSmallApps, label, appletId: null);
    }

    // A proven small Windows app (Calculator, Voice Recorder):
    // the applet is gone from the launcher, and this home entry
    // opens the installed small app instead.
    public static HomeScreenEntry ForSmallApp(string name)
    {
        return new HomeScreenEntry(
            HomeScreenEntryId.SmallApp, name, appletId: null,
            smallAppName: name);
    }

    public static HomeScreenEntry Exit(string label = "Exit")
    {
        return new HomeScreenEntry(HomeScreenEntryId.Exit, label, appletId: null);
    }

    public HomeScreenEntryId Id { get; }

    public string Label { get; }

    public AppletId? AppletId { get; }

    public IReadOnlyList<HomeScreenEntry> Children { get; }

    public string? AnnouncementText { get; }

    public string? SmallAppName { get; }

    public override string ToString()
    {
        return Label;
    }
}
