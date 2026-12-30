using System;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

// Documents stay separate from the website draft, media library and reset backups.
internal sealed class DocumentStore
{
    private readonly DirectoryInfo directory;

    public DocumentStore(string? directory = null)
    {
        directory ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                   "Glanzwerkstatt.Manager", "Dokumente");
        if (!Path.IsPathFullyQualified(directory)) throw new IOException("Kein lokales Benutzerprofil verfügbar.");
        this.directory = new DirectoryInfo(directory);
    }

    private static bool Supported(string extension) =>
        extension.ToLowerInvariant() is ".pdf" or ".jpg" or ".jpeg" or ".png";

    private void CheckDirectory()
    {
        foreach (var folder in new[] { directory.Parent, directory })
        {
            folder?.Refresh();
            if (folder is { Exists: true } && folder.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Eine Ordnerverknüpfung kann nicht als Ablage verwendet werden.");
        }
    }

    public string Folder()
    {
        CheckDirectory();
        directory.Create();
        return directory.FullName;
    }

    public FileInfo[] Files()
    {
        CheckDirectory();
        if (!directory.Exists) return [];
        return directory.GetFiles()
            .Where(file => Supported(file.Extension) && !file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            .OrderByDescending(file => file.CreationTimeUtc).ThenBy(file => file.Name).ToArray();
    }

    private static void Validate(string path, string extension)
    {
        using var stream = File.OpenRead(path);
        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            Span<byte> header = stackalloc byte[5];
            Span<byte> tail = stackalloc byte[(int)Math.Min(1024, stream.Length)];
            stream.ReadExactly(header);
            stream.Seek(-tail.Length, SeekOrigin.End);
            stream.ReadExactly(tail);
            if (!header.SequenceEqual("%PDF-"u8) || tail.IndexOf("%%EOF"u8) < 0)
                throw new InvalidDataException("Die Datei ist kein vollständiges PDF.");
            return;
        }

        var image = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ? image is not PngBitmapDecoder
                                                                       : image is not JpegBitmapDecoder)
            throw new InvalidDataException("Das Bildformat passt nicht zur Dateiendung.");
    }

    public FileInfo Import(string source)
    {
        var original = new FileInfo(source);
        if (!Supported(original.Extension) || original.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Bitte wähle eine PDF-, JPEG- oder PNG-Datei.");
        return Add(original.Name, temp => File.Copy(original.FullName, temp));
    }

    public FileInfo SaveScan(byte[] data) => Add($"Scan {DateTime.Now:yyyy-MM-dd HH-mm-ss}.jpg", temp =>
    {
        using var input = new MemoryStream(data, writable: false);
        using var output = File.Open(temp, FileMode.CreateNew, FileAccess.Write);
        // Some scanner drivers deliver BMP or TIFF even when JPEG is requested.
        var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.None, BitmapCacheOption.None);
        if (decoder is JpegBitmapDecoder) output.Write(data);
        else
        {
            var jpeg = new JpegBitmapEncoder { QualityLevel = 95 };
            jpeg.Frames.Add(decoder.Frames[0]);
            jpeg.Save(output);
        }
    });

    private FileInfo Add(string name, Action<string> write)
    {
        string folder = Folder();
        string temp = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            write(temp);
            File.SetAttributes(temp, FileAttributes.Normal);
            string extension = Path.GetExtension(name);
            Validate(temp, extension);
            string target = Path.Combine(folder, name);
            for (int i = 2; File.Exists(target); i++)
                target = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({i}){extension}");
            File.Move(temp, target);
            return new FileInfo(target);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private void CheckFile(FileInfo file)
    {
        CheckDirectory();
        file.Refresh();
        if (file.DirectoryName != directory.FullName || !Supported(file.Extension) ||
            !file.Exists || file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Die Datei ist in der Ablage nicht verfügbar. Bitte aktualisiere die Liste.");
    }

    public string OpenPath(FileInfo file)
    {
        CheckFile(file);
        Validate(file.FullName, file.Extension);
        return file.FullName;
    }

    public FileInfo Rename(FileInfo file, string name)
    {
        CheckFile(file);
        name = name.Trim();
        if (name.Length == 0 || name.EndsWith('.') || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("Bitte gib einen gültigen Dateinamen ohne Endung ein.");
        string target = Path.Combine(directory.FullName, name + file.Extension);
        if (target == file.FullName) return file;
        if (File.Exists(target)) throw new IOException("Dieser Dateiname ist schon vergeben.");
        File.Move(file.FullName, target);
        return new FileInfo(target);
    }

    public void Delete(FileInfo file)
    {
        CheckFile(file);
        file.Delete();
    }
}
