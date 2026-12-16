using System.Windows.Controls;

namespace AccessNote;

public partial class MailScreenView : UserControl
{
    public MailScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
}
