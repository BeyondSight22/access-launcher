using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace AccessLauncher;

// Setup and compose dialogs, built in code with labeled fields
// so NVDA reads each prompt. Tab moves, Enter in the last field
// confirms, Escape cancels.
internal sealed class MailSetupDialog : Window
{
    private readonly TextBox _emailBox;
    private readonly PasswordBox _passwordBox;
    private readonly TextBox _imapBox;
    private readonly TextBox _smtpBox;

    public string Email => _emailBox.Text;
    public string Password => _passwordBox.Password;
    public string ImapHost => _imapBox.Text;
    public string SmtpHost => _smtpBox.Text;

    public MailSetupDialog(string email)
    {
        Title = "My Mailbox Account Setup";
        Width = 520;
        Height = 460;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Set up your mail account. For Gmail, use an app password, " +
                   "not your regular password. Server names fill in automatically " +
                   "for Gmail, Outlook, Yahoo, and iCloud; leave them blank unless " +
                   "your provider gave you different ones. Your password is stored " +
                   "encrypted by Windows for your user account only.",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 12)
        });
        _emailBox = AddField(panel, "Email address", email);
        panel.Children.Add(new TextBlock { Text = "App password", FontSize = 16 });
        _passwordBox = new PasswordBox { FontSize = 18, Margin = new Thickness(0, 0, 0, 12) };
        AutomationProperties.SetName(_passwordBox, "App password");
        panel.Children.Add(_passwordBox);
        _imapBox = AddField(panel, "Incoming server, optional", "");
        _smtpBox = AddField(panel, "Outgoing server, optional", "");
        var save = new Button { Content = "Save and connect", FontSize = 18, Padding = new Thickness(12, 6, 12, 6) };
        save.Click += (_, _) => { DialogResult = true; Close(); };
        panel.Children.Add(save);
        Content = panel;
        Loaded += (_, _) => _emailBox.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        };
    }

    private static TextBox AddField(StackPanel panel, string label, string value)
    {
        panel.Children.Add(new TextBlock { Text = label, FontSize = 16 });
        var box = new TextBox
        {
            Text = value,
            FontSize = 18,
            Margin = new Thickness(0, 0, 0, 12)
        };
        AutomationProperties.SetName(box, label);
        panel.Children.Add(box);
        return box;
    }
}

internal sealed class MailComposeDialog : Window
{
    private readonly TextBox _toBox;
    private readonly TextBox _subjectBox;
    private readonly TextBox _bodyBox;

    public string To => _toBox.Text;
    public string Subject => _subjectBox.Text;
    public string Body => _bodyBox.Text;
    public List<string> AttachmentPaths { get; } = new();
    private readonly TextBlock _attachmentsText;

    public MailComposeDialog(string to, string subject, string body)
    {
        Title = "Write Message";
        Width = 640;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(20) };
        _toBox = AddField(panel, "To", to);
        _subjectBox = AddField(panel, "Subject", subject);
        panel.Children.Add(new TextBlock { Text = "Message", FontSize = 16 });
        _bodyBox = new TextBox
        {
            Text = body,
            FontSize = 18,
            Height = 260,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 12)
        };
        AutomationProperties.SetName(_bodyBox, "Message");
        panel.Children.Add(_bodyBox);
        _attachmentsText = new TextBlock
        {
            Text = "No attachments. Press Control A or the Attach files button to add files.",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(_attachmentsText, "Attachments");
        AutomationProperties.SetLiveSetting(_attachmentsText, AutomationLiveSetting.Assertive);
        panel.Children.Add(_attachmentsText);
        var attach = new Button
        {
            Content = "Attach files",
            FontSize = 18,
            Padding = new Thickness(12, 6, 12, 6),
            Margin = new Thickness(0, 0, 0, 8)
        };
        attach.Click += (_, _) => PickAttachments();
        panel.Children.Add(attach);
        var send = new Button { Content = "Send", FontSize = 18, Padding = new Thickness(12, 6, 12, 6) };
        send.Click += (_, _) => { DialogResult = true; Close(); };
        panel.Children.Add(send);
        Content = panel;
        Loaded += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_toBox.Text))
            {
                _toBox.Focus();
            }
            else
            {
                _bodyBox.Focus();
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
            else if (e.Key == Key.A && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                PickAttachments();
                e.Handled = true;
            }
            else if (e.Key == Key.S && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                DialogResult = true;
                Close();
            }
        };
    }

    private void PickAttachments()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Attach files",
            Multiselect = true,
            Filter = "All files (*.*)|*.*"
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        foreach (var file in dialog.FileNames)
        {
            if (!AttachmentPaths.Contains(file))
            {
                AttachmentPaths.Add(file);
            }
        }

        _attachmentsText.Text = AttachmentPaths.Count == 0
            ? "No attachments."
            : $"Attachments: {string.Join(", ", AttachmentPaths.Select(Path.GetFileName))}";
        AutomationProperties.SetName(_attachmentsText, _attachmentsText.Text);
        _bodyBox.Focus();
    }

    private static TextBox AddField(StackPanel panel, string label, string value)
    {
        panel.Children.Add(new TextBlock { Text = label, FontSize = 16 });
        var box = new TextBox
        {
            Text = value,
            FontSize = 18,
            Margin = new Thickness(0, 0, 0, 12)
        };
        AutomationProperties.SetName(box, label);
        panel.Children.Add(box);
        return box;
    }
}

internal sealed class MailSearchDialog : Window
{
    private readonly TextBox _queryBox;

    public string Query => _queryBox.Text;

    public MailSearchDialog()
    {
        Title = "Search My Mailbox";
        Width = 480;
        Height = 240;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Search this folder by sender, subject, or message text.",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15,
            Margin = new Thickness(0, 0, 0, 12)
        });
        panel.Children.Add(new TextBlock { Text = "Search for", FontSize = 16 });
        _queryBox = new TextBox
        {
            FontSize = 18,
            Margin = new Thickness(0, 0, 0, 12)
        };
        AutomationProperties.SetName(_queryBox, "Search for");
        panel.Children.Add(_queryBox);
        var search = new Button
        {
            Content = "Search",
            FontSize = 18,
            Padding = new Thickness(12, 6, 12, 6)
        };
        search.Click += (_, _) => { DialogResult = true; Close(); };
        panel.Children.Add(search);
        Content = panel;
        Loaded += (_, _) => _queryBox.Focus();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
            else if (e.Key == Key.Enter)
            {
                DialogResult = true;
                Close();
            }
        };
    }
}


internal sealed class MailSettingsDialog : Window
{
    private readonly ComboBox _countBox;
    private readonly CheckBox _confirmBox;
    public int MessagesPerFolder => int.Parse((string)_countBox.SelectedItem);
    public bool ConfirmDelete => _confirmBox.IsChecked == true;
    public MailSettingsDialog(MailLocalSettings settings)
    {
        Title = "My Mailbox Settings"; Width = 480; Height = 300;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Messages loaded per folder", FontSize = 16 });
        _countBox = new ComboBox { FontSize = 18, ItemsSource = new[] { "25", "50", "100" }, SelectedItem = settings.MessagesPerFolder.ToString() };
        AutomationProperties.SetName(_countBox, "Messages loaded per folder");
        panel.Children.Add(_countBox);
        _confirmBox = new CheckBox { Content = "Confirm before deleting a message", FontSize = 16, IsChecked = settings.ConfirmDelete, Margin = new Thickness(0,12,0,12) };
        AutomationProperties.SetName(_confirmBox, "Confirm before deleting a message");
        panel.Children.Add(_confirmBox);
        var save = new Button { Content = "Save", FontSize = 18 };
        save.Click += (_, _) => { DialogResult = true; Close(); };
        panel.Children.Add(save); Content = panel;
        Loaded += (_, _) => _countBox.Focus();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { DialogResult = false; Close(); } };
    }
}
