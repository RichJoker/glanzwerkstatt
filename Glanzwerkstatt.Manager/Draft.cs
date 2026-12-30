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
    internal sealed record Activity(DateTime When, string Action);
    private sealed record Document(Guid Revision, Dictionary<Area, List<ContentEntry>> Sections, List<Activity>? History = null);
    private const string Manifest = "Inhalte.json";
    private readonly string path;
    private readonly Dictionary<string, byte[]> imports = new();
    private Document document;

    public List<ContentEntry> this[Area area] => document.Sections[area];
    public DateTime? SavedAt { get; private set; }
    internal static string DefaultFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glanzwerkstatt.Manager");
    internal string Folder => Path.GetDirectoryName(path)!;
    internal IReadOnlyList<Activity> History => document.History ?? [];
    public Draft Reload() => new(Path.GetDirectoryName(path));

    public Draft(string? directory = null)
    {
        directory ??= DefaultFolder;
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

        AssignMissingKeys(document);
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

    internal static Dictionary<Area, List<ContentEntry>> Originals() => Website().Sections;

    // Older drafts had no identifiers. Match unchanged records before considering edits.
    private static void AssignMissingKeys(Document data)
    {
        if (data.Sections.Values.SelectMany(items => items).All(i => i.Key.Length > 0)) return;
        var defaults = Originals();
        foreach (var (area, rows) in data.Sections)
        {
            var seeds = defaults[area];
            var remaining = seeds.Where(s => rows.All(i => i.Key != s.Key)).ToList();
            void Match(Func<ContentEntry, ContentEntry, bool> matches)
            {
                foreach (var item in rows.Where(i => i.Key.Length == 0))
                {
                    var seed = remaining.FirstOrDefault(s => matches(item, s));
                    if (seed == null) continue;
                    item.Key = seed.Key;
                    remaining.Remove(seed);
                }
            }
            if (area == Area.Gallery) Match((i, s) => i.Source == s.Source);
            Match((i, s) => i.Group == s.Group && i.Title == s.Title);
            Match((i, s) => i.Title == s.Title || (i.Body != "" && i.Body == s.Body));
            if (rows.Count == seeds.Count) Match((i, s) => rows.IndexOf(i) == seeds.IndexOf(s));
            foreach (var item in rows.Where(i => i.Key.Length == 0)) item.Key = Guid.NewGuid().ToString("N");
        }
    }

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

    internal byte[] ImportedImage(string image)
    {
        if (imports.TryGetValue(image, out var bytes)) return bytes;
        using var file = ZipFile.OpenRead(path);
        return ReadImage(image, file);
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

    public void Save(string action = "Entwurf gespeichert") => Commit(action);
    public void FactoryReset() => Commit("Website zurückgesetzt", Website());

    public void Restore(FileInfo backup)
    {
        using var source = ZipFile.OpenRead(backup.FullName);
        Commit("Sicherung wiederhergestellt", ReadDocument(source), source);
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

    // Both archive updates and exports must use the currently saved revision.
    internal FileStream LockRevision()
    {
        Directory.CreateDirectory(Folder);
        var handle = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        try
        {
            using var archive = File.Exists(path) ? ZipFile.OpenRead(path) : null;
            if ((archive == null ? Guid.Empty : ReadDocument(archive).Revision) != document.Revision)
                throw new IOException("Der Entwurf hat sich in einem anderen Fenster geändert. Lade ihn vor dem Bearbeiten neu.");
            return handle;
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    private void Commit(string action, Document? replacement = null, ZipArchive? source = null)
    {
        using var saveLock = LockRevision();
        var next = (replacement ?? document) with
        {
            Revision = Guid.NewGuid(),
            History = History.Prepend(new Activity(DateTime.Now, action)).Take(3).ToList()
        };
        AssignMissingKeys(next);
        string temp = path + "." + next.Revision.ToString("N") + ".tmp";
        string backup = Path.Combine(Folder, $"Sicherung-{DateTime.Now:yyyyMMdd-HHmmss}-{next.Revision:N}.zip");
        try
        {
            using (var original = File.Exists(path) ? ZipFile.OpenRead(path) : null)
            {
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
