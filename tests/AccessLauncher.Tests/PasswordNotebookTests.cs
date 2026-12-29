namespace AccessLauncher.Tests;

// My Passwords Notebook (Kenneth, 2026-12-28): encrypted
// local vault, master password only, no recovery road.
public sealed class PasswordNotebookTests
{
    [Fact]
    public void Vault_RoundTripsAndWrongPasswordStaysLocked()
    {
        var plain = "[{\"Name\":\"Email\",\"Password\":\"correct horse\"}]";
        var vault = PasswordVaultCrypto.Encrypt(plain, "master-password-1");
        Assert.DoesNotContain("correct horse", vault);
        Assert.DoesNotContain("Email", vault);
        Assert.Equal(plain,
            PasswordVaultCrypto.TryDecrypt(vault, "master-password-1"));
        Assert.Null(
            PasswordVaultCrypto.TryDecrypt(vault, "wrong-password"));
        Assert.Null(PasswordVaultCrypto.TryDecrypt("not json", "x"));
        // Fresh salt and nonce every save: same words, new file.
        Assert.NotEqual(vault,
            PasswordVaultCrypto.Encrypt(plain, "master-password-1"));
    }

    [Fact]
    public void Entry_ListWordsNeverSpeakPassword()
    {
        var entry = new PasswordEntry
        {
            Name = "Email", Username = "kenneth",
            Password = "secret-words", Website = "example.com"
        };
        Assert.Equal("Email, user name kenneth, example.com",
            entry.ToString());
        Assert.DoesNotContain("secret-words", entry.ToString());
    }

    [Fact]
    public void Catalog_PasswordsNotebookIsSixteenthSmallApp()
    {
        var app = SmallAppCatalog.All[15];
        Assert.Equal("My Passwords Notebook", app.Name);
        Assert.Equal("MyPasswordsNotebook.exe", app.ExeName);
        Assert.Equal("0.20.41", app.AppVersion);
        Assert.Equal("My-Passwords-Notebook-v0.20.41-win-x64.zip",
            app.AssetName());
    }
}
