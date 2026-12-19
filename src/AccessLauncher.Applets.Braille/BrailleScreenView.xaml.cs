using System.Windows.Controls;

namespace AccessLauncher;

public partial class BrailleScreenView : UserControl
{
    public BrailleScreenView()
    {
        InitializeComponent();
    }

    internal TextBlock StatusTextControl => StatusText;
    internal TextBox PracticeBoxControl => PracticeBox;
    internal ListBox GuideListControl => GuideList;
}
