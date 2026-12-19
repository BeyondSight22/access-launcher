using System.Windows.Controls;

namespace AccessLauncher;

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
