using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace AccessLauncher;

// Voice guidance for lists: when a list selection changes and the
// list has keyboard focus, speak the newly selected item, the way
// a screen reader would. Covers every list in Access Launcher:
// main menu, files, notes, documents, settings, and the rest.
internal static class VoiceGuidanceListSpeaker
{
    private static bool _attached;

    public static void Attach(DependencyObject root, Func<AppSettings?> settings)
    {
        if (_attached)
        {
            return;
        }

        _attached = true;
        // A class handler catches every list in the app, including
        // screens that are collapsed at startup and lists created
        // later, which walking the visual tree missed.
        EventManager.RegisterClassHandler(
            typeof(ListBox),
            System.Windows.Controls.Primitives.Selector.SelectionChangedEvent,
            new SelectionChangedEventHandler((sender, _) =>
            {
                try
                {
                    if (sender is ListBox listBox)
                    {
                        SpeakSelection(listBox, settings);
                    }
                }
                catch
                {
                    // Voice guidance must never crash the app.
                }
            }));

        // Speak dialogs too (update prompts, confirmations), so
        // voice guidance does not go silent there.
        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler((sender, _) =>
            {
                try
                {
                if (sender is Window window &&
                    settings() is { VoiceGuidanceEnabled: true } speech &&
                    window is not MainWindowMarker)
                {
                    var text = DialogText(window);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        SpeechService.Speak(
                            text, speech.SpeechVoice, speech.SpeechRate, speech.SpeechVolume);
                    }
                }
                }
                catch
                {
                    // Voice guidance must never crash the app.
                }
            }));
    }

    private interface MainWindowMarker
    {
    }

    private static string DialogText(Window window)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(window.Title) &&
            window.Title != "Network Launcher")
        {
            parts.Add(window.Title);
        }

        foreach (var textBlock in FindTextBlocks(window))
        {
            if (!string.IsNullOrWhiteSpace(textBlock.Text) &&
                textBlock.Text.Length > 2)
            {
                parts.Add(textBlock.Text.Trim());
            }
        }

        return string.Join(". ", parts);
    }

    private static System.Collections.Generic.IEnumerable<TextBlock> FindTextBlocks(
        DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TextBlock textBlock)
            {
                yield return textBlock;
            }

            foreach (var nested in FindTextBlocks(child))
            {
                yield return nested;
            }
        }
    }

    private static void SpeakSelection(ListBox listBox, Func<AppSettings?> settings)
    {
        if (settings() is not { VoiceGuidanceEnabled: true } speech)
        {
            return;
        }

        if (!listBox.IsVisible || listBox.SelectedItem is null)
        {
            return;
        }

        var text = listBox.SelectedItem switch
        {
            string value => value,
            ListBoxItem item => AutomationProperties.GetName(item) is { Length: > 0 } name
                ? name
                : item.Content?.ToString() ?? string.Empty,
            var other => other.ToString() ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var position = listBox.Items.Count > 1
            ? $", {listBox.SelectedIndex + 1} of {listBox.Items.Count}"
            : string.Empty;
        SpeechService.Speak(
            text + position, speech.SpeechVoice, speech.SpeechRate, speech.SpeechVolume);
    }

    private static System.Collections.Generic.IEnumerable<ListBox> FindListBoxes(
        DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ListBox listBox)
            {
                yield return listBox;
            }

            foreach (var nested in FindListBoxes(child))
            {
                yield return nested;
            }
        }
    }
}
