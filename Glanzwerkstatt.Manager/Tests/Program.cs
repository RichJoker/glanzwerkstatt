using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Glanzwerkstatt.Manager;
using MySqlConnector;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var guard = new Mutex(true, @"Local\Glanzwerkstatt.Manager.Checks", out bool acquired);
        if (!acquired) throw new InvalidOperationException("Die MySQL-Tests laufen bereits.");
        var temp = Directory.CreateTempSubdirectory("Glanzwerkstatt-Test-");
        var database = new ManagerDatabase(temp.FullName);
        ResetTestDatabase(database);
        try
        {
            var app = new App();
            app.InitializeComponent();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var window = new MainWindow(temp.FullName);
            Click(window.SignIn);
            var view = (Dashboard)window.Content;
            var editor = view.Editor;
            Check(editor.LoadDraft(temp.FullName), "Entwurf öffnen");
            CheckNavigation(view);
            CheckEditor(view, editor, temp.FullName);
            CheckDocuments(view, temp.FullName);
            Click(view.SignOut);
            Check(window.Content == window.Login, "Abmelden");
            CheckLogin(window, temp.FullName);
            window.Close();
            CheckUpgrade(temp.FullName);
            CheckMigration(database, temp.FullName);
            Console.WriteLine("Alle lokalen Prüfungen erfolgreich.");
        }
        finally
        {
            ResetTestDatabase(database);
            foreach (var name in new[] { "Website", "Vorschau", "Dokumente", "Alt" })
            {
                var folder = new DirectoryInfo(Path.Combine(temp.FullName, name));
                if (!folder.Exists || folder.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                foreach (var file in folder.GetFiles()) file.Delete();
                folder.Delete();
            }
            foreach (var file in temp.GetFiles()) file.Delete();
            temp.Delete();
        }
    }

    private static void ResetTestDatabase(ManagerDatabase database)
    {
        using var connection = database.Connect();
        using var identity = new MySqlCommand("SELECT CONCAT(DATABASE(), '/', CURRENT_USER())", connection);
        Check(identity.ExecuteScalar() as string == ManagerDatabase.TestSchema + "/gw_test@127.0.0.1",
            "Tests nur in der separaten Testdatenbank ausführen");
        using var reset = new MySqlCommand(
            "DELETE FROM documents; DELETE FROM admins; UPDATE manager_state SET direct_access=1, migrated=0 WHERE id=1",
            connection);
        reset.ExecuteNonQuery();
    }

    private static void Expect<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException(message);
    }

    private static void CheckMigration(ManagerDatabase database, string directory)
    {
        ResetTestDatabase(database);
        string password = Guid.NewGuid().ToString();
        const string email = "alt@example.org";
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);
        string path = Path.Combine(directory, "Anmeldung.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { Email = email, Salt = salt, Hash = hash }));
        var folder = Directory.CreateDirectory(Path.Combine(directory, "Dokumente"));
        string pdf = Path.Combine(folder.FullName, "Beleg.pdf");
        File.WriteAllText(pdf, "unvollständig");
        var login = new LocalLogin(directory);
        Expect<MigrationException>(() => _ = login.Enabled, "Fehlerhafte Altdaten abweisen");
        using (var connection = database.Connect())
        using (var check = new MySqlCommand(
            "SELECT (SELECT COUNT(*) FROM admins) + (SELECT COUNT(*) FROM documents) + migrated FROM manager_state",
            connection))
            Check(Convert.ToInt32(check.ExecuteScalar()) == 0, "Fehlerhafte Übernahme vollständig zurückrollen");
        File.WriteAllText(pdf, "%PDF-1.4\n%%EOF");
        Check(login.Enabled && login.Verify(email, password), "Bestehende Anmeldung übernehmen");
        var store = new DocumentStore(folder.FullName);
        var file = store.Files().Single();
        Check(File.ReadAllBytes(store.OpenPath(file)).SequenceEqual(File.ReadAllBytes(pdf)), "Altes PDF übernehmen");
        store.Delete(file);
        Check(store.Files().Length == 0 && File.Exists(pdf) && File.Exists(path), "Originale nur einmal übernehmen");
    }

    private static void CheckNavigation(Dashboard view)
    {
        void SizeTo(int width, int height)
        {
            view.Measure(new Size(width, height));
            view.Arrange(new Rect(0, 0, width, height));
            view.UpdateLayout();
        }
        SizeTo(390, 790);
        Check(view.CompactBar.Visibility == Visibility.Visible && view.Sidebar.Visibility == Visibility.Collapsed,
            "Kompakte Navigation");
        Click(view.ShowMenu);
        Check(view.Sidebar.Visibility == Visibility.Visible && !view.Workspace.IsEnabled, "Menü geöffnet");
        Click(view.HideMenu);
        Check(view.Workspace.IsEnabled && view.Sidebar.Visibility == Visibility.Collapsed, "Menü geschlossen");
        SizeTo(1144, 711);
        Check(view.Sidebar.Visibility == Visibility.Visible && view.CompactBar.Visibility == Visibility.Collapsed,
            "Seitennavigation");
        view.Gallery.IsChecked = true;
        view.Home.IsChecked = true;
        Check(view.Filmstrip.Items.Count == 3, "Bilder auf dem Dashboard");
        Click(view.Metrics.Children.OfType<Button>().Single(b => (string)b.Tag == "Video"));
        Check(view.Gallery.IsChecked == true && view.Editor.Entries.SelectedItem is ContentEntry { IsVideo: true },
            "Video direkt bearbeiten");
        view.Home.IsChecked = true;
        Click(view.EditHome);
        Check(view.Pages.IsChecked == true && view.Editor.Entries.SelectedItem is ContentEntry { Key: "p0" } &&
            !view.Editor.IsDirty, "Startseite direkt bearbeiten");
    }

    private static void CheckLogin(MainWindow window, string directory)
    {
        var login = new LocalLogin(directory);
        const string email = "test@example.org";
        string password = Guid.NewGuid().ToString();
        Check(!login.Enabled, "Direktzugang beim ersten Start");
        login.Enable(email, password);
        Check(!File.Exists(Path.Combine(directory, "Anmeldung.json")) && new LocalLogin(directory).Enabled,
            "Anmeldung in MySQL");
        const string other = "zweiter@example.org";
        string secret = Guid.NewGuid().ToString();
        Expect<UnauthorizedAccessException>(() => login.AddAdmin(email, "falsch", other, secret), "Admin bestätigen");
        login.AddAdmin(email, password, other, secret);
        Expect<InvalidOperationException>(() => login.AddAdmin(email, password, other.ToUpperInvariant(), secret),
            "Doppelte E-Mail verhindern");
        Expect<InvalidOperationException>(() => login.RemoveAdmin(email, password, email), "Eigenes Konto schützen");
        Expect<InvalidOperationException>(() => login.Disable(password), "Keine Deaktivierung mit zwei Konten");
        Check(login.Verify(other.ToUpperInvariant(), secret) && !login.Verify(other, password), "Zweiter Admin");
        window.Email.Text = email;
        window.Password.Password = "falsch";
        Click(window.SignIn);
        Check(window.Content == window.Login && window.Password.Password.Length == 0, "Falsche Anmeldung");
        window.Password.Password = password;
        Click(window.SignIn);
        Check(window.Content is Dashboard, "Anmeldung mit Kennwort");
        var dashboard = (Dashboard)window.Content;
        dashboard.Settings.IsChecked = true;
        Check(dashboard.ResetPage.AdminList.Items.Count == 2, "Beide Konten in den Einstellungen");
        Click(dashboard.SignOut);
        login.RemoveAdmin(email, password, other);
        Check(!login.Verify(other, secret), "Entferntes Konto gesperrt");
        try { login.Disable("falsch"); throw new InvalidOperationException("Passwortprüfung fehlt."); }
        catch (UnauthorizedAccessException) { }
        login.Disable(password);
        Check(!login.Enabled, "Abschalten der Anmeldesperre");
    }

    private static void CheckDocuments(Dashboard view, string directory)
    {
        var store = new DocumentStore(Path.Combine(directory, "Dokumente"));
        var file = Path.Combine(directory, "Import.jpg");
        using (var picture = typeof(Draft).Assembly.GetManifestResourceStream(
                   "Glanzwerkstatt.Manager.Assets.Galerie.porsche-showroom-rear.jpg")!)
        using (var output = File.Create(file)) picture.CopyTo(output);
        var first = store.Import(file);
        var second = store.Import(file);
        Check(first.Name != second.Name, "Gleichnamige Dokumente");
        var scan = store.SaveScan(File.ReadAllBytes(file));
        var renamed = store.Rename(first, "Rechnung");
        Expect<IOException>(() => store.Delete(first), "Kein Löschen veralteter Einträge");
        var reopened = new DocumentStore(Path.Combine(directory, "Dokumente"));
        string preview = reopened.OpenPath(reopened.Files().Single(f => f.Id == renamed.Id));
        Check(File.ReadAllBytes(preview).SequenceEqual(File.ReadAllBytes(file)), "Bild vollständig in MySQL");
        var export = new DirectoryInfo(reopened.Folder());
        Check(export.GetFiles().Length == 3 && File.ReadAllBytes(Path.Combine(export.FullName, renamed.Name))
            .SequenceEqual(File.ReadAllBytes(file)), "Export der vollständigen Ablage");
        foreach (var copy in export.GetFiles()) copy.Delete();
        export.Delete();
        export.Parent!.Delete();
        view.Files.IsChecked = true;
        view.DocumentPage.DocumentSearch.Text = "Rechnung";
        Check(view.DocumentPage.DocumentList.Items.Count == 1, "Dokument suchen");
        view.Scan.IsChecked = true;
        Check(view.DocumentPage.DocumentList.Items.Count == 3 && view.DocumentPage.ScanPage.Visibility == Visibility.Visible,
              "Scanansicht mit importierten Dateien");
        store.Delete(renamed);
        Check(!File.Exists(preview), "Temporäre Kopie entfernt");
        Check(File.Exists(file) && store.Files().Length == 2 && File.Exists(store.OpenPath(scan)), "Original bleibt erhalten");
        store.ReleasePreviews();
    }

    private static void CheckUpgrade(string directory)
    {
        var old = Directory.CreateDirectory(Path.Combine(directory, "Alt"));
        var sections = Draft.Originals();
        foreach (var item in sections.Values.SelectMany(items => items)) item.Key = "";
        sections[Area.Pages][0].Title = "Lokale Überschrift";
        sections[Area.Prices].Reverse();
        sections[Area.Gallery].RemoveAt(1);
        using (var zip = ZipFile.Open(Path.Combine(old.FullName, "Entwurf.zip"), ZipArchiveMode.Create))
        using (var stream = zip.CreateEntry("Inhalte.json").Open())
            JsonSerializer.Serialize(stream, new { Revision = Guid.NewGuid(), Sections = sections });
        var data = new Draft(old.FullName);
        Check(data[Area.Pages][0].Key == "p0" && data[Area.Pages][0].Title == "Lokale Überschrift" &&
              data[Area.Gallery][1].Key == "g2" && data[Area.Prices][^1].Key == "r0", "Bestehende Entwürfe zuordnen");
    }

    private static void CheckEditor(Dashboard view, ContentEditor editor, string directory)
    {
        var data = editor.Data!;
        Check(data[Area.Gallery].Count(i => !i.IsVideo) == 12 && data[Area.Gallery].Count(i => i.IsVideo) == 13,
              "Galeriedaten");
        Check(data[Area.Gallery].All(i => i.Thumbnail != null), "Vorschaubilder");
        view.Pages.IsChecked = true;
        view.Measure(new Size(1144, 711));
        view.Arrange(new Rect(0, 0, 1144, 711));
        view.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        editor.Search.Text = "Öffnungszeiten";
        Check(editor.Entries.Items.Count > 0, "Inhalte suchen");
        editor.Search.Clear();
        editor.Entries.SelectedIndex = 0;
        Check(!editor.IsDirty, "Lesen und Suchen ändern den Entwurf nicht");
        editor.NameBox.Text = "Neue Überschrift";
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        Check(editor.IsDirty && editor.Preview.PreviewTitle.Text == "Neue Überschrift", "Textvorschau");
        view.Prices.IsChecked = true;
        editor.PriceBox.Text = "ab 75 €";
        view.Banners.IsChecked = true;
        Click(editor.AddButton);
        editor.NameBox.Text = "Aktion";
        editor.TargetPage.SelectedIndex = 2;
        editor.StartDate.SelectedDate = new DateTime(2027, 1, 1);
        editor.Theme.SelectedIndex = 2;
        editor.VisibleCheck.IsChecked = true;
        Click(editor.Up);
        view.Popups.IsChecked = true;
        editor.Frequency.SelectedIndex = 2;
        view.Gallery.IsChecked = true;
        editor.Entries.SelectedIndex = 1;
        var item = data[Area.Gallery][1];
        var filename = Path.Combine(directory, "testbild.jpg");
        // Use the same embedded photo as the app and simulate an independent original file.
        try
        {
            using (var picture = typeof(Draft).Assembly.GetManifestResourceStream(
                       "Glanzwerkstatt.Manager.Assets.Galerie." + item.Image)!)
            using (var output = File.Create(filename)) picture.CopyTo(output);
            data.ImportImage(item, filename);
        }
        finally { File.Delete(filename); }
        editor.AltBox.Text = "Testbild";
        Click(editor.Down);
        view.Pages.IsChecked = true;
        Check(editor.NameBox.Text == "Neue Überschrift", "Bereich wechseln");
        Check(File.Exists(LocalWebsite.Generate(data, preview: true)) && data.SavedAt == null, "Vorschau ohne Speichern");
        Check(ApplicationCommands.Save.CanExecute(null, editor.NameBox), "Speicherbefehl verfügbar");
        ApplicationCommands.Save.Execute(null, editor.NameBox);
        Check(!editor.IsDirty, "Speichern");
        var website = Path.Combine(directory, "Website");
        var script = File.ReadAllText(Path.Combine(website, "inhalte.js"));
        Check(File.Exists(Path.Combine(website, "galerie.html")) && File.Exists(Path.Combine(website, "index.html"))
              && script.Contains("Aktion") && script.Contains("Testbild") && Directory.GetFiles(website, "foto-*").Length == 1,
              "Website nach Strg+S");
        Check(script == File.ReadAllText(Path.Combine(directory, "Vorschau", "inhalte.js")), "Vorschau aktualisiert");
        view.Home.IsChecked = true;
        Check(view.History.Items.Count == 1 && view.StoragePercent.Text.Contains('%'), "Lokale Übersicht");

        var saved = data.Reload();
        Check(saved[Area.Pages][0].Title == "Neue Überschrift" && saved[Area.Prices][0].Price == "ab 75 €", "Texte und Preise");
        var banner = saved[Area.Banners][0];
        Check(banner.Title == "Aktion" && banner.Group == "Galerie" && banner.Palette == 2 && banner.Start?.Year == 2027 && banner.Enabled, "Banner");
        Check(saved[Area.Popups][0].Frequency == 2, "Pop-up");
        Check(saved[Area.Gallery][2].Alt == "Testbild" && saved.Preview(saved[Area.Gallery][2]) != null, "Bild ohne Original");
        saved[Area.Gallery].RemoveAt(2);
        saved.Save();
        Check(saved.Reload()[Area.Gallery].Count == 24, "Eintrag entfernen");
        try
        {
            data.Save();
            throw new InvalidOperationException("Veralteter Entwurf überschreibt aktuellere Daten.");
        }
        catch (IOException) { }
        try
        {
            LocalWebsite.Generate(data);
            throw new InvalidOperationException("Altes Fenster überschreibt neuere Website.");
        }
        catch (IOException) { }
        try
        {
            data.FactoryReset();
            throw new InvalidOperationException("Veralteter Entwurf darf keinen Reset durchführen.");
        }
        catch (IOException) { }
        Check(saved.Backups().Length == 0 && saved.Reload()[Area.Gallery].Count == 24, "Konflikt beim Reset");
        CheckFactoryReset(saved, directory);
    }

    private static void CheckFactoryReset(Draft draft, string directory)
    {
        draft[Area.Pages][0].Title = "Ungespeicherte Änderung";
        var image = Path.Combine(directory, "import.jpg");
        using (var picture = typeof(Draft).Assembly.GetManifestResourceStream(
                   "Glanzwerkstatt.Manager.Assets.Galerie." + draft[Area.Gallery][0].Image)!)
        using (var output = File.Create(image)) picture.CopyTo(output);
        draft.ImportImage(draft[Area.Popups][0], image);
        File.Delete(image);
        var previous = Enum.GetValues<Area>().ToDictionary(area => area, area => JsonSerializer.Serialize(draft[area]));
        draft.FactoryReset();

        var reset = draft.Reload();
        LocalWebsite.Generate(reset);
        Check(!Directory.EnumerateFiles(Path.Combine(directory, "Website"), "foto-*").Any(), "Bild nach Reset entfernt");
        foreach (var (area, name) in new[] { (Area.Pages, "Texte"), (Area.Prices, "Preise"), (Area.Gallery, "Galerie") })
        {
            using var seed = typeof(Draft).Assembly.GetManifestResourceStream($"Glanzwerkstatt.Manager.Assets.{name}.json")!;
            var expected = JsonSerializer.Deserialize<ContentEntry[]>(seed);
            Check(JsonSerializer.Serialize(reset[area]) == JsonSerializer.Serialize(expected), "Website-Stand " + name);
        }
        Check(reset[Area.Banners].Count == 0 && reset[Area.Popups].Count == 0, "Keine Beispielaktionen nach Reset");
        Check(reset[Area.Gallery].All(item => item.Thumbnail != null), "Originalbilder geladen");
        var backup = reset.Backups().Single();
        reset.Restore(backup);
        var restored = reset.Reload();
        LocalWebsite.Generate(restored);
        Check(restored.History.Count == 3 && Directory.EnumerateFiles(Path.Combine(directory, "Website"), "foto-*").Count() == 1,
              "Verlauf und Website nach Wiederherstellung");
        foreach (var area in previous.Keys)
            Check(JsonSerializer.Serialize(restored[area]) == previous[area], "Wiederherstellung " + area);
        Check(restored.Preview(restored[Area.Popups][0]) != null, "Ungespeicherten Bildimport wiederherstellen");
        Check(restored.Backups().Length == 2, "Sicherung vor Wiederherstellung");

        var broken = new FileInfo(Path.Combine(directory, "defekt.zip"));
        File.WriteAllText(broken.FullName, "ungültige Sicherung");
        try
        {
            restored.Restore(broken);
            throw new InvalidOperationException("Ungültige Sicherung angenommen.");
        }
        catch (InvalidDataException) { }
        Check(restored.Reload()[Area.Pages][0].Title == "Ungespeicherte Änderung", "Fehlgeschlagene Wiederherstellung");
    }

    private static void Click(Button button)
    {
        void WaitForLogin()
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (button.Name == "SignIn" && !button.IsEnabled)
            {
                Check(timer.Elapsed.TotalSeconds < 30, "Zeitüberschreitung bei der Anmeldung");
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Thread.Sleep(5);
            }
        }
        WaitForLogin();
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        WaitForLogin();
    }
    private static void Check(bool success, string action)
    {
        if (!success) throw new InvalidOperationException(action);
    }
}
