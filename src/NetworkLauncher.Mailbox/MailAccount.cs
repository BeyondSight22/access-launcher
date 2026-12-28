using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AccessLauncher;

// The mail account, stored in %LocalAppData%\AccessLauncher.
// The password (an app password for Gmail) is encrypted with
// Windows DPAPI for the current user, never stored in plain text.
internal sealed class MailAccount
{
    public string Email { get; set; } = "";
    public string ImapHost { get; set; } = "";
    public int ImapPort { get; set; } = 993;
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public string ProtectedPassword { get; set; } = "";

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", "mail-account.json");

    public string Password
    {
        get
        {
            try
            {
                var bytes = Convert.FromBase64String(ProtectedPassword);
                return Encoding.UTF8.GetString(
                    ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser));
            }
            catch
            {
                return "";
            }
        }
        set
        {
            var bytes = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
            ProtectedPassword = Convert.ToBase64String(bytes);
        }
    }

    public static MailAccount? Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            return JsonSerializer.Deserialize<MailAccount>(File.ReadAllText(FilePath));
        }
        catch
        {
            return null;
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }

    // Server presets so setup is just email plus app password.
    public static (string Imap, string Smtp) PresetFor(string email)
    {
        var domain = email.Split('@').LastOrDefault()?.ToLowerInvariant() ?? "";
        return domain switch
        {
            "gmail.com" or "googlemail.com" => ("imap.gmail.com", "smtp.gmail.com"),
            "outlook.com" or "hotmail.com" or "live.com" or "msn.com" =>
                ("outlook.office365.com", "smtp.office365.com"),
            "yahoo.com" or "ymail.com" => ("imap.mail.yahoo.com", "smtp.mail.yahoo.com"),
            "icloud.com" or "me.com" or "mac.com" => ("imap.mail.me.com", "smtp.mail.me.com"),
            "aol.com" => ("imap.aol.com", "smtp.aol.com"),
            _ => ("imap." + domain, "smtp." + domain)
        };
    }
}


// My Mailbox local settings only; credentials stay in the
// DPAPI-encrypted account file above, never chat/memory.
internal sealed class MailLocalSettings
{
    public int MessagesPerFolder { get; set; } = 50;
    public bool ConfirmDelete { get; set; } = true;
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AccessLauncher", "my-mailbox-settings.json");
    public static MailLocalSettings Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<MailLocalSettings>(File.ReadAllText(FilePath)) ?? new() : new(); }
        catch { return new(); }
    }
    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}
