using System.Windows.Controls;

namespace AccessLauncher;

public partial class ChatScreenView : UserControl
{
    public ChatScreenView()
    {
        InitializeComponent();
    }

    internal ListBox BridgeListControl => BridgeList;
    internal TextBlock StatusTextControl => StatusText;
}
