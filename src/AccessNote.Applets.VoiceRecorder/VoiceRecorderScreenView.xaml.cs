using System.Windows.Controls;

namespace AccessNote;

public partial class VoiceRecorderScreenView : UserControl
{
    public VoiceRecorderScreenView()
    {
        InitializeComponent();
    }

    internal TextBlock StatusTextControl => StatusText;
    internal ListBox RecordingsListControl => RecordingsList;
}
