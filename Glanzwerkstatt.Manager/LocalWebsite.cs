using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Glanzwerkstatt.Manager;

// Only the two public pages and editor data belong in the local website.
// Reference existing media in place, including the large gallery videos.
internal static class LocalWebsite
{
    internal static string Generate(Draft draft, bool preview = false)
    {
        var root = SiteRoot();
        using var exportLock = draft.LockRevision();
        string output = Path.Combine(draft.Folder, preview ? "Vorschau" : "Website");
        Directory.CreateDirectory(output);
        var data = Enum.GetValues<Area>().ToDictionary(area => area.ToString(), area => draft[area]);
        var originals = Draft.Originals().Values.SelectMany(list => list).ToDictionary(item => item.Key);
        var images = new Dictionary<string, string>();
        foreach (var item in data.Values.SelectMany(list => list).Where(i => i.Image.StartsWith("Bilder/", StringComparison.Ordinal)))
        {
            if (!Regex.IsMatch(item.Image, @"\ABilder/[a-f0-9]{32}\.(?:png|jpe?g|webp)\z"))
                throw new InvalidDataException("Der Dateiname eines importierten Bildes ist ungültig.");
            string name = "foto-" + Path.GetFileName(item.Image);
            string target = Path.Combine(output, name);
            if (!File.Exists(target)) WriteFile(target, stream => stream.Write(draft.ImportedImage(item.Image)));
            images[item.Key] = name;
        }

        string assets = new Uri(Path.Combine(root, "assets") + Path.DirectorySeparatorChar).AbsoluteUri;
        string config = JsonSerializer.Serialize(new { data, originals, images });
        string script = "window.managerContent = " + config + ";\n" +
            string.Join("\n;\n", new[] { "init.js", "pages.js", "catalog.js", "campaigns.js" }.Select(Resource));
        string styles = string.Join("\n", typeof(LocalWebsite).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix) && name.EndsWith(".css"))
            .Select(name => Resource(name[ResourcePrefix.Length..])));

        foreach (string page in new[] { "index.html", "galerie.html" })
        {
            string html = File.ReadAllText(Path.Combine(root, page));
            // file:// cannot use a cross-origin preload. site.css loads the same local font.
            html = Regex.Replace(html, """<link\s+rel="preload"\s+as="font"[^>]*>""", "")
                .Replace("\"assets/", "\"" + assets)
                .Replace("src=\"https://www.google.com/maps?", "data-map=\"https://www.google.com/maps?")
                .Replace("</head>", "<style>" + styles + "</style>\n</head>");
            int insertion = html.LastIndexOf("<script>", StringComparison.Ordinal);
            if (insertion < 0) throw new InvalidDataException($"Vorlage {page} konnte nicht gelesen werden.");
            html = html.Insert(insertion, "<script src=\"inhalte.js\"></script>\n");
            WriteText(Path.Combine(output, page), html);
        }

        // Both pages switch to the new revision through the same file.
        WriteText(Path.Combine(output, "inhalte.js"), script);
        foreach (string file in Directory.EnumerateFiles(output, "foto-*"))
        {
            var name = Path.GetFileName(file);
            if (Regex.IsMatch(name, @"\Afoto-[a-f0-9]{32}\.(?:png|jpe?g|webp)\z") && !images.ContainsValue(name))
                File.Delete(file);
        }
        return Path.Combine(output, "index.html");
    }

    private const string ResourcePrefix = "Glanzwerkstatt.Manager.Preview.";

    private static string Resource(string name)
    {
        using var stream = typeof(LocalWebsite).Assembly.GetManifestResourceStream(ResourcePrefix + name)
            ?? throw new InvalidDataException("Vorschau fehlt: " + name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string SiteRoot()
    {
        var folder = new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "Website"));
        while (folder != null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "index.html")) &&
                File.Exists(Path.Combine(folder.FullName, "galerie.html")) &&
                File.Exists(Path.Combine(folder.FullName, "assets", "site.js"))) return folder.FullName;
            folder = folder.Parent;
        }
        throw new DirectoryNotFoundException("Die lokalen Website-Dateien fehlen. Starte die App im Projekt oder im vollständigen Ausgabeordner.");
    }

    private static void WriteText(string path, string value) =>
        WriteFile(path, stream =>
        {
            using var writer = new StreamWriter(stream);
            writer.Write(value);
        });

    private static void WriteFile(string path, Action<Stream> write)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Open(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) write(stream);
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
