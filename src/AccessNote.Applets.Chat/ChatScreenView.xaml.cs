using System.Windows.Controls;

namespace AccessNote;

public partial class ChatScreenView : UserControl
{
    public ChatScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
}
