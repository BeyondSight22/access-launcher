using System.Windows.Controls;

namespace AccessNote;

public partial class BrowserScreenView : UserControl
{
    public BrowserScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
}
