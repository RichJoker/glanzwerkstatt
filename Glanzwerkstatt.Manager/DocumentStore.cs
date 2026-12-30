using MySqlConnector;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

internal sealed record StoredDocument(long Id, string Name, DateTime CreationTimeUtc)
{
    public DateTime CreationTime => CreationTimeUtc.ToLocalTime();
    public string Extension => Path.GetExtension(Name).ToLowerInvariant();
}

// Only the one-time migration reads the former Dokumente directory.
internal sealed class DocumentStore
{
    private const int MaxBytes = 127 * 1024 * 1024; // Leave room for metadata in a 128 MiB MySQL packet.
    private readonly DirectoryInfo legacy;
    private readonly string profile;
    private static readonly ConcurrentDictionary<string, (string Profile, long Id)> previews = new();

    static DocumentStore()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => CleanPreviews();
    }

    public DocumentStore(string? directory = null)
    {
        directory ??= Path.Combine(Draft.DefaultFolder, "Dokumente");
        if (!Path.IsPathFullyQualified(directory)) throw new IOException("Kein lokales Benutzerprofil verfügbar.");
        legacy = new DirectoryInfo(directory);
        profile = legacy.Parent?.FullName ?? throw new IOException("Ungültiger Ordner für Dokumente.");
    }

    private MySqlConnection Open() => new ManagerDatabase(profile).Open();

    public StoredDocument[] Files()
    {
        using var connection = Open();
        using var command = new MySqlCommand(
            "SELECT id, name, created_at FROM documents ORDER BY created_at DESC, name", connection);
        using var rows = command.ExecuteReader();
        var result = new List<StoredDocument>();
        while (rows.Read())
            result.Add(new(rows.GetInt64(0), rows.GetString(1), DateTime.SpecifyKind(rows.GetDateTime(2), DateTimeKind.Utc)));
        return result.ToArray();
    }

    private static bool Supported(string extension) =>
        extension.ToLowerInvariant() is ".pdf" or ".jpg" or ".jpeg" or ".png";

    // Names from the database are also checked before creating any file for Windows.
    private static void CheckName(string name)
    {
        string stem = Path.GetFileNameWithoutExtension(name);
        string device = stem.Split('.')[0].TrimEnd().ToUpperInvariant();
        if (name.Length > 255 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !Supported(Path.GetExtension(name)) || string.IsNullOrWhiteSpace(stem) || stem.EndsWith('.') ||
            device is "CON" or "AUX" or "PRN" or "NUL" or "CONIN$" or "CONOUT$" ||
            (device.Length == 4 && (device[..3] is "LPT" or "COM") && "0123456789¹²³".Contains(device[3])))
            throw new InvalidDataException("Wähle einen gültigen Dateinamen für eine PDF-, JPEG- oder PNG-Datei.");
    }

    private static void Validate(string name, byte[] bytes)
    {
        CheckName(name);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Eine Datei darf höchstens 127 MB groß sein.");
        string extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension == ".pdf")
        {
            var tail = bytes.AsSpan(Math.Max(0, bytes.Length - 1024));
            if (!bytes.AsSpan().StartsWith("%PDF-"u8) || tail.IndexOf("%%EOF"u8) < 0)
                throw new InvalidDataException("Die Datei ist kein vollständiges PDF.");
            return;
        }

        using var stream = new MemoryStream(bytes, writable: false);
        var image = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        if (extension == ".png" ? image is not PngBitmapDecoder : image is not JpegBitmapDecoder)
            throw new InvalidDataException("Das Bildformat passt nicht zur Dateiendung.");
    }

    private static byte[] ReadSource(FileInfo original)
    {
        CheckName(original.Name);
        if (original.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Dateiverknüpfungen können nicht importiert werden.");
        using var input = original.OpenRead();
        if (input.Length > MaxBytes) throw new InvalidDataException("Eine Datei darf höchstens 127 MB groß sein.");
        var bytes = new byte[(int)input.Length];
        input.ReadExactly(bytes);
        return bytes;
    }

    public StoredDocument Import(string source)
    {
        var original = new FileInfo(source);
        var bytes = ReadSource(original);
        using var connection = Open();
        return Add(connection, original.Name, bytes, DateTime.UtcNow);
    }

    public StoredDocument SaveScan(byte[] data)
    {
        using var input = new MemoryStream(data, writable: false);
        // Some scanner drivers deliver BMP or TIFF even when JPEG is requested.
        var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.None, BitmapCacheOption.None);
        if (decoder is not JpegBitmapDecoder)
        {
            using var output = new MemoryStream();
            var jpeg = new JpegBitmapEncoder { QualityLevel = 95 };
            jpeg.Frames.Add(decoder.Frames[0]);
            jpeg.Save(output);
            data = output.ToArray();
        }
        using var connection = Open();
        return Add(connection, $"Scan {DateTime.Now:yyyy-MM-dd HH-mm-ss}.jpg", data, DateTime.UtcNow);
    }

    internal void ImportLegacy(MySqlConnection connection, MySqlTransaction transaction)
    {
        CheckFolder(legacy.Parent!);
        CheckFolder(legacy);
        if (!legacy.Exists) return;
        foreach (var original in legacy.EnumerateFiles().Where(f => Supported(f.Extension)))
        {
            if (original.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            try { Add(connection, original.Name, ReadSource(original), original.CreationTimeUtc, transaction); }
            catch (Exception ex) when (ex is not MySqlException)
            {
                throw new MigrationException($"„{original.Name}“ konnte nicht übernommen werden. " +
                    "Prüfe die Datei im bisherigen Ordner „Dokumente“ (max. 127 MiB) und versuche es erneut.", ex);
            }
        }
    }

    private static StoredDocument Add(MySqlConnection connection, string name, byte[] content, DateTime utc,
                                      MySqlTransaction? migration = null)
    {
        Validate(name, content);
        utc = utc.AddTicks(-(utc.Ticks % 10)); // MySQL DATETIME(6) precision.
        using var insert = new MySqlCommand(
            "INSERT INTO documents(name, created_at, content) VALUES (@name, @created, @content)",
            connection, migration);
        var filename = insert.Parameters.Add("@name", MySqlDbType.VarChar);
        insert.Parameters.AddWithValue("@created", utc);
        insert.Parameters.Add("@content", MySqlDbType.LongBlob).Value = content;
        insert.Prepare(); // Binary transfer, avoiding SQL escaping of large blobs.

        string candidate = name;
        string stem = Path.GetFileNameWithoutExtension(name);
        for (int n = 2; ; n++)
        {
            filename.Value = candidate;
            try
            {
                insert.ExecuteNonQuery();
                return new(insert.LastInsertedId, candidate, utc);
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                // The unique index also handles simultaneous imports by two windows.
                if (migration != null)
                {
                    using var existing = new MySqlCommand(
                        "SELECT id, created_at, content FROM documents WHERE name=@name", connection, migration);
                    existing.Parameters.AddWithValue("@name", candidate);
                    using var row = existing.ExecuteReader();
                    if (row.Read() && content.AsSpan().SequenceEqual((byte[])row["content"]))
                        return new(row.GetInt64(0), candidate, DateTime.SpecifyKind(row.GetDateTime(1), DateTimeKind.Utc));
                }
                string suffix = $" ({n}){Path.GetExtension(name)}";
                int length = Math.Min(255 - suffix.Length, stem.Length);
                if (char.IsHighSurrogate(stem[length - 1])) length--;
                candidate = stem[..length] + suffix;
            }
        }
    }

    // Case-sensitive name plus original creation time guard against stale lists and reused IDs.
    private const string Current = " WHERE id=@id AND CAST(name AS BINARY)=CAST(@old AS BINARY) AND created_at=@created";

    private static MySqlCommand Command(MySqlConnection connection, string sql, StoredDocument file)
    {
        var command = new MySqlCommand(sql + Current, connection);
        command.Parameters.AddWithValue("@id", file.Id);
        command.Parameters.AddWithValue("@old", file.Name);
        command.Parameters.AddWithValue("@created", file.CreationTimeUtc);
        return command;
    }

    private static IOException Stale() => new("Das Dokument wurde geändert oder gelöscht. Bitte aktualisiere die Ablage.");

    public StoredDocument Rename(StoredDocument file, string name)
    {
        string nextName = name.Trim() + Path.GetExtension(file.Name);
        CheckName(nextName);
        using var connection = Open();
        using var command = Command(connection, "UPDATE documents SET name=@new", file);
        command.Parameters.AddWithValue("@new", nextName);
        try
        {
            if (command.ExecuteNonQuery() != 1) throw Stale();
        }
        catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            throw new IOException("Dieser Dateiname ist schon vergeben.");
        }
        CleanPreviews(profile, file.Id);
        return file with { Name = nextName };
    }

    public void Delete(StoredDocument file)
    {
        using var connection = Open();
        using var command = Command(connection, "DELETE FROM documents", file);
        if (command.ExecuteNonQuery() != 1) throw Stale();
        CleanPreviews(profile, file.Id);
    }

    private static string WriteCopy(string directory, string name, byte[] content)
    {
        Validate(name, content);
        string target = Path.Combine(directory, name);
        var output = File.Open(target, FileMode.CreateNew, FileAccess.Write);
        try
        {
            using (output) output.Write(content);
        }
        catch
        {
            RemoveCopy(target);
            throw;
        }
        return target;
    }

    public string OpenPath(StoredDocument file)
    {
        using var connection = Open();
        using var command = Command(connection, "SELECT content FROM documents", file);
        if (command.ExecuteScalar() is not byte[] data) throw Stale();
        var temp = Directory.CreateTempSubdirectory("Glanzwerkstatt-Dokument-");
        try
        {
            string target = WriteCopy(temp.FullName, file.Name, data);
            previews[target] = (profile, file.Id);
            return target;
        }
        catch
        {
            RemoveEmptyFolder(temp.FullName);
            throw;
        }
    }

    public void ReleasePreviews() => CleanPreviews(profile);

    private static void CleanPreviews(string? owner = null, long? id = null)
    {
        foreach (var (path, document) in previews)
        {
            if (owner != null && document.Profile != owner || id != null && document.Id != id) continue;
            if (!RemoveCopy(path)) continue; // An open viewer may still hold the file. Retry on exit.
            previews.TryRemove(path, out _);
            RemoveEmptyFolder(Path.GetDirectoryName(path)!);
        }
    }

    private static bool RemoveCopy(string path)
    {
        try
        {
            CheckFolder(new DirectoryInfo(Path.GetDirectoryName(path)!));
            File.Delete(path);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static void RemoveEmptyFolder(string path)
    {
        try { Directory.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void CheckFolder(DirectoryInfo folder)
    {
        folder.Refresh();
        if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Eine Ordnerverknüpfung kann nicht als Ablage verwendet werden.");
    }

    // An explicit export is independent of the database. Never overwrite an earlier export.
    public string Folder()
    {
        var root = new DirectoryInfo(Path.Combine(profile, "Dokumentexporte"));
        CheckFolder(root.Parent!);
        CheckFolder(root);
        using var connection = Open();
        using var query = new MySqlCommand("SELECT name, content FROM documents ORDER BY id", connection);
        using var rows = query.ExecuteReader();
        if (!rows.HasRows) throw new InvalidOperationException("In der Ablage sind keine Dokumente vorhanden.");
        var snapshot = root.CreateSubdirectory($"{DateTime.Now:yyyy-MM-dd HH-mm-ss}-{Guid.NewGuid().ToString("N")[..8]}");
        CheckFolder(snapshot);
        var copied = new List<string>();
        try
        {
            while (rows.Read())
                copied.Add(WriteCopy(snapshot.FullName, rows.GetString(0), (byte[])rows.GetValue(1)));
            return snapshot.FullName;
        }
        catch
        {
            foreach (string path in copied) RemoveCopy(path);
            RemoveEmptyFolder(snapshot.FullName);
            throw;
        }
    }
}
