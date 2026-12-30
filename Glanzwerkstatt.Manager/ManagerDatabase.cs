using MySqlConnector;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Glanzwerkstatt.Manager;

internal sealed class MigrationException(string message, Exception cause) : IOException(message, cause);

// Only the default Windows profile uses the real database. Injected test profiles
// use a dedicated MySQL account with access to the test schema only.
internal sealed class ManagerDatabase(string directory)
{
    internal const string TestSchema = "glanzwerkstatttest";
    private const int Port = 33307;
    private static readonly string Root = Path.Combine(Draft.DefaultFolder, "MySQL");
    private readonly bool test = !Path.GetFullPath(directory).Equals(
        Path.GetFullPath(Draft.DefaultFolder), StringComparison.OrdinalIgnoreCase);

    private string ConnectionString()
    {
        if (!File.Exists(Path.Combine(Root, "installed")))
            throw new FileNotFoundException("Die lokale MySQL-Installation fehlt.");
        var encrypted = File.ReadAllBytes(Path.Combine(Root, test ? "test.dpapi" : "client.dpapi"));
        byte[] password = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        try
        {
            return new MySqlConnectionStringBuilder
            {
                Server = "127.0.0.1",
                Port = Port,
                UserID = test ? "gw_test" : "gw_manager",
                Password = Encoding.UTF8.GetString(password),
                Database = test ? TestSchema : "glanzwerkstatt",
                SslMode = MySqlSslMode.VerifyCA,
                SslCa = Path.Combine(Root, "data", "ca.pem"),
                ConnectionTimeout = 4,
                MaximumPoolSize = 8,
                DateTimeKind = MySqlDateTimeKind.Utc,
                AllowLoadLocalInfile = false
            }.ConnectionString;
        }
        finally { CryptographicOperations.ZeroMemory(password); }
    }

    private static bool Listening() => IPGlobalProperties.GetIPGlobalProperties()
        .GetActiveTcpListeners().Any(endpoint => endpoint.Port == Port);

    private static void StartIfNeeded()
    {
        using var mutex = new Mutex(false, @"Local\Glanzwerkstatt.Manager.MySQL");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("MySQL wird bereits gestartet.");
        }
        catch (AbandonedMutexException) { /* Current thread now owns the mutex. */ }
        try
        {
            if (Listening()) return;
            var version = File.ReadAllText(Path.Combine(Root, "installed")).Trim();
            if (!Version.TryParse(version, out var release) || release.Major != 8 || release.Minor != 4)
                throw new InvalidDataException("Unbekannte MySQL-Version.");
            var start = new ProcessStartInfo(Path.Combine(Root, $"mysql-{release}-winx64", "bin", "mysqld.exe"))
            {
                WorkingDirectory = Root, UseShellExecute = false, CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            start.ArgumentList.Add("--defaults-file=" + Path.Combine(Root, "my.ini"));
            start.ArgumentList.Add("--bind-address=127.0.0.1");
            start.ArgumentList.Add("--mysqlx=OFF");
            using var server = Process.Start(start) ?? throw new IOException("MySQL konnte nicht gestartet werden.");
            var timer = Stopwatch.StartNew();
            while (!Listening())
            {
                if (server.HasExited || timer.Elapsed.TotalSeconds > 12)
                    throw new IOException("MySQL ist noch nicht verfügbar. Prüfe MySQL\\server.err.");
                Thread.Sleep(150);
            }
        }
        finally { mutex.ReleaseMutex(); }
    }

    internal MySqlConnection Open()
    {
        var connection = Connect();
        try
        {
            using var check = new MySqlCommand("SELECT migrated FROM manager_state WHERE id=1", connection);
            if (check.ExecuteScalar() is not { } value || value == DBNull.Value)
                throw new InvalidDataException("Der Datenbankstatus fehlt.");
            if (!Convert.ToBoolean(value)) Migrate(connection);
            return connection;
        }
        catch { connection.Dispose(); throw; }
    }

    internal MySqlConnection Connect()
    {
        string settings = ConnectionString();
        if (!Listening()) StartIfNeeded();
        var connection = new MySqlConnection(settings);
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }

    private void Migrate(MySqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var check = new MySqlCommand(
            "SELECT migrated FROM manager_state WHERE id=1 FOR UPDATE", connection, transaction);
        if (check.ExecuteScalar() is not { } value || value == DBNull.Value)
            throw new InvalidDataException("Der Datenbankstatus fehlt.");
        if (!Convert.ToBoolean(value))
        {
            try { new LocalLogin(directory).ImportLegacy(connection, transaction); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
                                       or System.Text.Json.JsonException)
            {
                throw new MigrationException("Die bisherige Anmeldung ist nicht lesbar. Prüfe „Anmeldung.json“ " +
                    "im lokalen Manager-Ordner und versuche es erneut.", ex);
            }
            new DocumentStore(Path.Combine(directory, "Dokumente")).ImportLegacy(connection, transaction);
            using var done = new MySqlCommand("UPDATE manager_state SET migrated=1 WHERE id=1", connection, transaction);
            done.ExecuteNonQuery();
        }
        transaction.Commit();
    }
}
