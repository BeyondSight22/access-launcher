using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace AccessLauncher;

public partial class BrowserScreenView : UserControl
{
    public BrowserScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
    internal TextBlock StatusTextControl => StatusText;
    internal WebView2 WebViewControl => WebView;
}
