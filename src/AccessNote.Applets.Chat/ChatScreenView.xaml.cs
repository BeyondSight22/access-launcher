using System.Windows.Controls;
using Microsoft.Web.WebView2.Wpf;

namespace AccessNote;

public partial class ChatScreenView : UserControl
{
    public ChatScreenView()
    {
        InitializeComponent();
    }

    internal TextBox AddressBoxControl => AddressBox;
    internal ListBox SitesListControl => SitesList;
    internal TextBlock StatusTextControl => StatusText;
    internal WebView2 WebViewControl => WebView;
}
