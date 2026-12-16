using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace AccessNote;

// Voice guidance for lists: when a list selection changes and the
// list has keyboard focus, speak the newly selected item, the way
// a screen reader would. Covers every list in Access Launcher:
// main menu, files, notes, documents, settings, and the rest.
internal static class VoiceGuidanceListSpeaker
{
    public static void Attach(DependencyObject root, Func<AppSettings?> settings)
    {
        foreach (var listBox in FindListBoxes(root))
        {
            listBox.SelectionChanged += (_, _) => SpeakSelection(listBox, settings);
        }
    }

    private static void SpeakSelection(ListBox listBox, Func<AppSettings?> settings)
    {
        if (settings() is not { VoiceGuidanceEnabled: true } speech)
        {
            return;
        }

        if (!listBox.IsKeyboardFocusWithin || listBox.SelectedItem is null)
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
