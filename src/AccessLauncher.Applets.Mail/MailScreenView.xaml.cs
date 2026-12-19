using System.Windows.Controls;

namespace AccessLauncher;

public partial class MailScreenView : UserControl
{
    public MailScreenView()
    {
        InitializeComponent();
    }

    internal ListBox FoldersListControl => FoldersList;
    internal ListBox MessagesListControl => MessagesList;
    internal TextBox BodyBoxControl => BodyBox;
    internal TextBlock StatusTextControl => StatusText;
}
