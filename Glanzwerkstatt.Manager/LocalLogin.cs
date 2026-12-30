using MySqlConnector;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;

namespace Glanzwerkstatt.Manager;

internal sealed class LocalLogin(string directory)
{
    private sealed record Credentials(string Email, byte[] Salt, byte[] Hash);
    private readonly ManagerDatabase database = new(directory);

    internal bool Enabled
    {
        get
        {
            using var connection = database.Open();
            return RequiresLogin(connection);
        }
    }

    // Only the explicit direct-access setting can unlock the app. A missing row is an error.
    // Every account change first locks that same row, including creation of the first admin.
    private static bool RequiresLogin(MySqlConnection connection, MySqlTransaction? transaction = null)
    {
        const string sql = "SELECT direct_access = 1 FROM manager_state WHERE id = 1";
        using var state = new MySqlCommand(transaction == null ? sql : sql + " FOR UPDATE", connection, transaction);
        var direct = state.ExecuteScalar();
        if (direct is null or DBNull) throw new InvalidDataException("Der Anmeldestatus fehlt.");
        if (!Convert.ToBoolean(direct)) return true;

        using var check = new MySqlCommand("SELECT 1 FROM admins LIMIT 1", connection, transaction);
        if (check.ExecuteScalar() != null)
            throw new InvalidDataException("Der Anmeldestatus passt nicht zu den vorhandenen Administratorkonten.");
        return false;
    }

    private static void SetDirectAccess(MySqlConnection connection, MySqlTransaction transaction, bool direct)
    {
        using var update = new MySqlCommand("UPDATE manager_state SET direct_access = @direct WHERE id = 1", connection, transaction);
        update.Parameters.AddWithValue("@direct", direct);
        update.ExecuteNonQuery();
    }

    private static byte[] Hash(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);

    private static Credentials NewCredentials(string email, string password)
    {
        email = email.Trim();
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Gib eine gültige E-Mail-Adresse ein.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new ArgumentException("Wähle ein Passwort mit mindestens 12 Zeichen.");
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        return new Credentials(email, salt, Hash(password, salt));
    }

    private static void Insert(MySqlConnection connection, MySqlTransaction transaction, Credentials credentials)
    {
        using var command = new MySqlCommand(
            "INSERT INTO admins (email, salt, password_hash) VALUES (@email, @salt, @hash)", connection, transaction);
        command.Parameters.AddWithValue("@email", credentials.Email);
        command.Parameters.AddWithValue("@salt", credentials.Salt);
        command.Parameters.AddWithValue("@hash", credentials.Hash);
        try { command.ExecuteNonQuery(); }
        catch (MySqlException ex) when (ex.Number == 1062)
        {
            throw new InvalidOperationException("Für diese E-Mail-Adresse besteht bereits ein Administratorkonto.", ex);
        }
    }

    internal void ImportLegacy(MySqlConnection connection, MySqlTransaction transaction)
    {
        Credentials? credentials;
        try
        {
            using var input = File.OpenRead(Path.Combine(directory, "Anmeldung.json"));
            credentials = JsonSerializer.Deserialize<Credentials>(input);
        }
        catch (FileNotFoundException) { return; }
        catch (DirectoryNotFoundException) { return; }
        if (credentials is not { Salt.Length: 16, Hash.Length: 32 } || string.IsNullOrWhiteSpace(credentials.Email)
            || credentials.Email.Length > 254)
            throw new InvalidDataException("Die bisherige Anmeldedatei ist ungültig.");
        if (RequiresLogin(connection, transaction))
            throw new InvalidOperationException("Die Anmeldung ist bereits aktiv.");
        Insert(connection, transaction, credentials);
        SetDirectAccess(connection, transaction, false);
    }

    internal void Enable(string email, string password)
    {
        var credentials = NewCredentials(email, password);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        if (RequiresLogin(connection, transaction))
            throw new InvalidOperationException("Die Anmeldung ist bereits aktiv.");
        Insert(connection, transaction, credentials);
        SetDirectAccess(connection, transaction, false);
        transaction.Commit();
    }

    private static bool Verify(MySqlConnection connection, MySqlTransaction? transaction, string email, string password)
    {
        using var command = new MySqlCommand(
            "SELECT salt, password_hash FROM admins WHERE email = @email", connection, transaction);
        command.Parameters.AddWithValue("@email", email.Trim());
        byte[] salt = new byte[16], expected = new byte[32];
        bool found;
        using (var reader = command.ExecuteReader())
        {
            found = reader.Read();
            if (found)
            {
                salt = (byte[])reader[0];
                expected = (byte[])reader[1];
            }
        }
        // Perform the same work for an unknown address as for a wrong password.
        byte[] candidate = Hash(password, salt);
        try { return CryptographicOperations.FixedTimeEquals(candidate, expected) && found; }
        finally { CryptographicOperations.ZeroMemory(candidate); }
    }

    internal bool Verify(string email, string password)
    {
        using var connection = database.Open();
        return Verify(connection, null, email, password);
    }

    private static string[] AdminEmails(MySqlConnection connection, MySqlTransaction? transaction)
    {
        using var command = new MySqlCommand("SELECT email FROM admins ORDER BY id", connection, transaction);
        using var reader = command.ExecuteReader();
        var emails = new List<string>();
        while (reader.Read()) emails.Add(reader.GetString(0));
        return emails.ToArray();
    }

    internal string[] AdminEmails()
    {
        using var connection = database.Open();
        return AdminEmails(connection, null);
    }

    private static void Authorize(MySqlConnection connection, MySqlTransaction transaction, string signedInEmail, string password)
    {
        if (!RequiresLogin(connection, transaction) || string.IsNullOrWhiteSpace(signedInEmail)
            || !Verify(connection, transaction, signedInEmail, password))
            throw new UnauthorizedAccessException("Prüfe dein aktuelles Passwort oder melde dich erneut an.");
    }

    internal void AddAdmin(string signedInEmail, string currentPassword, string email, string password)
    {
        var credentials = NewCredentials(email, password);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Authorize(connection, transaction, signedInEmail, currentPassword);
        Insert(connection, transaction, credentials);
        transaction.Commit();
    }

    internal void RemoveAdmin(string signedInEmail, string currentPassword, string email)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Authorize(connection, transaction, signedInEmail, currentPassword);
        using var delete = new MySqlCommand(
            "DELETE FROM admins WHERE email = @email AND email <> @actor", connection, transaction);
        delete.Parameters.AddWithValue("@email", email.Trim());
        delete.Parameters.AddWithValue("@actor", signedInEmail.Trim());
        if (delete.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Das Konto fehlt oder ist dein eigenes Konto.");
        transaction.Commit();
    }

    internal void Disable(string password, string? signedInEmail = null)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        if (!RequiresLogin(connection, transaction) || AdminEmails(connection, transaction) is not [var email])
            throw new InvalidOperationException("Die Anmeldung lässt sich nur bei genau einem Administratorkonto deaktivieren.");
        if (!Verify(connection, transaction, signedInEmail ?? email, password))
            throw new UnauthorizedAccessException("Prüfe dein aktuelles Passwort oder melde dich erneut an.");

        using var delete = new MySqlCommand("DELETE FROM admins WHERE email = @email", connection, transaction);
        delete.Parameters.AddWithValue("@email", email);
        if (delete.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Das Konto wurde bereits geändert.");
        SetDirectAccess(connection, transaction, true);
        transaction.Commit();
    }
}
