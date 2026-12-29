using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AccessLauncher;

// One entry in My Passwords Notebook (Kenneth, 2026-12-28).
// The list never speaks the password itself; copying it is
// its own deliberate key.
public sealed class PasswordEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string Website { get; set; } = "";
    public string Note { get; set; } = "";

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Name) ? "Untitled entry" : Name.Trim();

    public override string ToString()
    {
        var parts = new List<string> { DisplayName };
        if (!string.IsNullOrWhiteSpace(Username))
            parts.Add("user name " + Username.Trim());
        if (!string.IsNullOrWhiteSpace(Website))
            parts.Add(Website.Trim());
        return string.Join(", ", parts);
    }
}

// The notebook file is encrypted with the person's own
// master password: PBKDF2-SHA256 stretches the password
// into an AES-256-GCM key, so the file on disk holds no
// readable passwords and a wrong master password simply
// does not open it. Local only, no account, no server, and
// no recovery road: a forgotten master password means the
// notebook cannot be opened, by anyone. That plain limit
// is stated in the app before the first password is set.
public static class PasswordVaultCrypto
{
    public const int Iterations = 600_000;
    private const int SaltBytes = 16;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int KeyBytes = 32;

    private sealed class VaultFile
    {
        public string Salt { get; set; } = "";
        public string Nonce { get; set; } = "";
        public string Cipher { get; set; } = "";
        public int Iterations { get; set; }
    }

    public static string Encrypt(string plainText, string masterPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        var key = DeriveKey(masterPassword, salt, Iterations);
        var plain = Encoding.UTF8.GetBytes(plainText);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagBytes];
        using var aes = new AesGcm(key, TagBytes);
        aes.Encrypt(nonce, plain, cipher, tag);
        CryptographicOperations.ZeroMemory(key);
        var combined = new byte[cipher.Length + tag.Length];
        cipher.CopyTo(combined, 0);
        tag.CopyTo(combined, cipher.Length);
        return JsonSerializer.Serialize(new VaultFile
        {
            Salt = Convert.ToBase64String(salt),
            Nonce = Convert.ToBase64String(nonce),
            Cipher = Convert.ToBase64String(combined),
            Iterations = Iterations
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    // Null means wrong master password or a damaged file;
    // the app says so plainly and stays locked.
    public static string? TryDecrypt(string vaultJson, string masterPassword)
    {
        try
        {
            var file = JsonSerializer.Deserialize<VaultFile>(vaultJson);
            if (file is null || file.Iterations <= 0)
                return null;
            var salt = Convert.FromBase64String(file.Salt);
            var nonce = Convert.FromBase64String(file.Nonce);
            var combined = Convert.FromBase64String(file.Cipher);
            if (combined.Length < TagBytes)
                return null;
            var cipher = combined[..^TagBytes];
            var tag = combined[^TagBytes..];
            var key = DeriveKey(masterPassword, salt, file.Iterations);
            var plain = new byte[cipher.Length];
            using var aes = new AesGcm(key, TagBytes);
            aes.Decrypt(nonce, cipher, tag, plain);
            CryptographicOperations.ZeroMemory(key);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            return null;
        }
    }

    private static byte[] DeriveKey(
        string masterPassword, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(masterPassword),
            salt, iterations, HashAlgorithmName.SHA256, KeyBytes);
}
