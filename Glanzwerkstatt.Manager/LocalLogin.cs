using System;
using System.IO;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;

namespace Glanzwerkstatt.Manager;

// This gates access to the app. Files in the Windows profile are not encrypted.
internal sealed class LocalLogin(string directory)
{
    private sealed record Credentials(string Email, byte[] Salt, byte[] Hash);
    private readonly string path = Path.Combine(directory, "Anmeldung.json");

    internal bool Enabled
    {
        get
        {
            // Only a missing file permits direct entry. Inaccessible data must not unlock the app.
            try { File.GetAttributes(path); return true; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }
    }

    private static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);

    internal void Enable(string email, string password)
    {
        email = email.Trim();
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Gib eine gültige E-Mail-Adresse ein.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new ArgumentException("Wähle ein Passwort mit mindestens 12 Zeichen.");
        if (Enabled) throw new InvalidOperationException("Die Anmeldung ist bereits aktiv.");

        Directory.CreateDirectory(directory);
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        var credentials = new Credentials(email, salt, Hash(password, salt));
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var output = File.Open(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                JsonSerializer.Serialize(output, credentials);
            File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private Credentials Read()
    {
        using var input = File.OpenRead(path);
        var credentials = JsonSerializer.Deserialize<Credentials>(input);
        if (credentials is not { Salt.Length: 16, Hash.Length: 32 } || string.IsNullOrWhiteSpace(credentials.Email))
            throw new InvalidDataException("Die lokale Anmeldedatei ist beschädigt.");
        return credentials;
    }

    private static bool Matches(Credentials credentials, string password)
    {
        byte[] candidate = Hash(password, credentials.Salt);
        bool matches = CryptographicOperations.FixedTimeEquals(candidate, credentials.Hash);
        CryptographicOperations.ZeroMemory(candidate);
        return matches;
    }

    internal bool Verify(string email, string password)
    {
        var credentials = Read();
        return Matches(credentials, password) &&
               string.Equals(credentials.Email, email.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    internal void Disable(string password)
    {
        if (!Matches(Read(), password)) throw new UnauthorizedAccessException("Das Passwort ist falsch.");
        File.Delete(path);
    }
}
