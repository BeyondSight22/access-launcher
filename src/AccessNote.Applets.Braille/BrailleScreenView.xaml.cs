using System.Windows.Controls;

namespace AccessNote;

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
