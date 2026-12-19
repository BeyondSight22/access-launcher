using System.Windows.Controls;

namespace AccessLauncher;

public partial class ChatScreenView : UserControl
{
    public ChatScreenView()
    {
        InitializeComponent();
    }

    internal ListBox ConversationsListControl => ConversationsList;
    internal TextBox MessagesBoxControl => MessagesBox;
    internal TextBox ComposeBoxControl => ComposeBox;
    internal TextBlock StatusTextControl => StatusText;
}
