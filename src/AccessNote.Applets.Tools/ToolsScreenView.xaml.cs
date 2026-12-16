using System.Windows;
using System.Windows.Controls;

namespace AccessNote;

public partial class ToolsScreenView : UserControl
{
    public ToolsScreenView()
    {
        InitializeComponent();
    }

    internal TextBlock HeaderTextControl => HeaderText;
    internal ListBox ToolsListControl => ToolsList;
    internal Grid WordProcessorPanelControl => WordProcessorPanel;
    internal ListBox DocumentsListControl => DocumentsList;
    internal RichTextBox EditorControl => Editor;
}
