using System.Windows.Controls;

namespace AccessLauncher;

public partial class VoiceRecorderScreenView : UserControl
{
    public VoiceRecorderScreenView()
    {
        InitializeComponent();
    }

    internal TextBlock StatusTextControl => StatusText;
    internal ListBox RecordingsListControl => RecordingsList;
}
