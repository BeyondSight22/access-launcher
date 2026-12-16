using System.Windows.Controls;

namespace AccessNote;

public partial class FilesScreenView : UserControl
{
    public FilesScreenView()
    {
        InitializeComponent();
    }

    internal TextBlock CurrentFolderTextControl => CurrentFolderText;
    internal ListBox FilesListControl => FilesList;
    internal TextBox SearchBoxControl => SearchBox;
}
