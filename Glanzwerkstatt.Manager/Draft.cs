using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

// A single local archive holds the edited text and copies of imported pictures.
// Images already shipped with the app are referenced by resource name.
internal sealed class Draft
{
    private sealed record Document(Guid Revision, Dictionary<Area, List<ContentEntry>> Sections);
    private const string Manifest = "Inhalte.json";
    private readonly string path;
    private readonly Dictionary<string, byte[]> imports = new();
    private Document document;

    public List<ContentEntry> this[Area area] => document.Sections[area];
    public DateTime? SavedAt { get; private set; }
    public Draft Reload() => new(Path.GetDirectoryName(path));

    public Draft(string? directory = null)
    {
        directory ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                   "Glanzwerkstatt.Manager");
        path = Path.Combine(directory, "Entwurf.zip");
        using var file = File.Exists(path) ? ZipFile.OpenRead(path) : null;
        if (file != null)
        {
            document = ReadDocument(file);
            SavedAt = File.GetLastWriteTime(path);
        }
        else
        {
            document = Website();
            // These are editor examples for the first visit only, not website content.
            this[Area.Banners].Add(new() { Title = "Reifenwechsel in Alzey", Body = "Jetzt einen Termin in der Werkstatt sichern.",
                Group = "Alle Seiten", Label = "Termin anfragen", Link = "#kontakt", Enabled = false });
            this[Area.Popups].Add(new() { Title = "Glanz bis ins Detail", Body = "Entdecke unsere Pakete für die Innenraumpflege.",
                Group = "Startseite", Label = "Pakete ansehen", Link = "#pakete", Enabled = false, Palette = 1 });
        }

        LoadImages(document, file);
    }

    private static Document Website() => new(Guid.Empty, new()
    {
        [Area.Pages] = Seed("Texte"),
        [Area.Prices] = Seed("Preise"),
        [Area.Gallery] = Seed("Galerie"),
        [Area.Banners] = [],
        [Area.Popups] = []
    });

    private void LoadImages(Document data, ZipArchive? file)
    {
        foreach (var item in data.Sections.Values.SelectMany(items => items).Where(i => i.Image != ""))
            item.Thumbnail = Decode(ReadImage(item.Image, file), 128);
    }

    private static Document ReadDocument(ZipArchive file)
    {
        using var stream = file.GetEntry(Manifest)?.Open() ?? throw new InvalidDataException();
        var data = JsonSerializer.Deserialize<Document>(stream, Options) ?? throw new InvalidDataException();
        if (data.Sections == null || Enum.GetValues<Area>().Any(a => data.Sections.GetValueOrDefault(a) == null)
            || data.Sections.Values.SelectMany(items => items).Any(i => i == null || i.Image == null))
            throw new InvalidDataException();
        return data;
    }

    private static readonly JsonSerializerOptions Options = new() { RespectNullableAnnotations = true, WriteIndented = true };

    private static Stream Resource(string name) =>
        typeof(Draft).Assembly.GetManifestResourceStream("Glanzwerkstatt.Manager.Assets." + name)
            ?? throw new InvalidDataException("Ressource fehlt: " + name);

    private static List<ContentEntry> Seed(string name)
    {
        using var stream = Resource(name + ".json");
        return JsonSerializer.Deserialize<List<ContentEntry>>(stream, Options) ?? throw new InvalidDataException();
    }

    private static byte[] ReadBytes(Stream source)
    {
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }

    private byte[] ReadImage(string image, ZipArchive? file)
    {
        if (imports.TryGetValue(image, out var bytes)) return bytes;
        using var source = image.StartsWith("Bilder/", StringComparison.Ordinal)
            ? file?.GetEntry(image)?.Open() ?? throw new InvalidDataException()
            : Resource("Galerie." + image);
        return ReadBytes(source);
    }

    private static BitmapImage Decode(byte[] bytes, int size)
    {
        using var input = new MemoryStream(bytes, writable: false);
        var info = BitmapFrame.Create(input, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        int width = info.PixelWidth;
        int height = info.PixelHeight;
        input.Position = 0;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        if (width > height) bitmap.DecodePixelWidth = Math.Min(width, size);
        else bitmap.DecodePixelHeight = Math.Min(height, size);
        bitmap.StreamSource = input;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    public BitmapSource? Preview(ContentEntry item)
    {
        if (item.Image == "") return null;
        using var file = item.Image.StartsWith("Bilder/", StringComparison.Ordinal) && !imports.ContainsKey(item.Image)
            ? ZipFile.OpenRead(path) : null;
        return Decode(ReadImage(item.Image, file), 800);
    }

    public void ImportImage(ContentEntry target, string filename)
    {
        string extension = Path.GetExtension(filename).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            throw new InvalidDataException("Bitte wähle ein JPEG-, PNG- oder WebP-Bild.");
        if (new FileInfo(filename).Length > 32 * 1024 * 1024)
            throw new InvalidDataException("Bitte wähle ein Bild bis 32 MB.");

        var bytes = File.ReadAllBytes(filename);
        var thumbnail = Decode(bytes, 128);
        string name = $"Bilder/{Guid.NewGuid():N}{extension}";
        imports[name] = bytes;
        target.Source = Path.GetFileName(filename);
        target.Thumbnail = thumbnail;
        target.Image = name;
    }

    public FileInfo[] Backups()
    {
        var directory = new DirectoryInfo(Path.GetDirectoryName(path)!);
        return directory.Exists
            ? directory.GetFiles("Sicherung-*.zip").OrderByDescending(file => file.LastWriteTimeUtc).ToArray()
            : [];
    }

    public void Save() => Commit();
    public void FactoryReset() => Commit(Website());

    public void Restore(FileInfo backup)
    {
        using var source = ZipFile.OpenRead(backup.FullName);
        Commit(ReadDocument(source), source);
    }

    private void WriteArchive(string destination, Document data, ZipArchive? source)
    {
        using var output = ZipFile.Open(destination, ZipArchiveMode.Create);
        using (var stream = output.CreateEntry(Manifest).Open())
            JsonSerializer.Serialize(stream, data, Options);
        var images = data.Sections.Values.SelectMany(items => items).Select(i => i.Image).Distinct();
        foreach (string image in images.Where(name => name.StartsWith("Bilder/", StringComparison.Ordinal)))
        {
            using var stream = output.CreateEntry(image, CompressionLevel.NoCompression).Open();
            stream.Write(ReadImage(image, source));
        }
    }

    private void Commit(Document? replacement = null, ZipArchive? source = null)
    {
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        using var saveLock = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        var next = (replacement ?? document) with { Revision = Guid.NewGuid() };
        string temp = path + "." + next.Revision.ToString("N") + ".tmp";
        string backup = Path.Combine(directory, $"Sicherung-{DateTime.Now:yyyyMMdd-HHmmss}-{next.Revision:N}.zip");
        try
        {
            using (var original = File.Exists(path) ? ZipFile.OpenRead(path) : null)
            {
                if ((original == null ? Guid.Empty : ReadDocument(original).Revision) != document.Revision)
                    throw new IOException("Der Entwurf hat sich in einem anderen Fenster geändert. Lade ihn vor dem Bearbeiten neu.");

                if (replacement != null)
                {
                    // Validate the replacement before backing up all edits, including pending imports.
                    LoadImages(next, source);
                    WriteArchive(backup + ".tmp", document, original);
                    File.Move(backup + ".tmp", backup);
                }
                WriteArchive(temp, next, source ?? original);
            }
            File.Move(temp, path, overwrite: true);
            document = next;
            imports.Clear();
            SavedAt = File.GetLastWriteTime(path);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
            if (File.Exists(backup + ".tmp")) File.Delete(backup + ".tmp");
        }
    }
}
