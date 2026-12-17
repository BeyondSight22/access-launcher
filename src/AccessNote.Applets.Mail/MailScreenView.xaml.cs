using System.Windows.Controls;

namespace AccessNote;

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
