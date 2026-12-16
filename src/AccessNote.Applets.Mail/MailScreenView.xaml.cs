using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace AccessNote;

public partial class MailScreenView : UserControl
{
    public MailScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
    internal TextBlock StatusTextControl => StatusText;
    internal WebView2 WebViewControl => WebView;
}
