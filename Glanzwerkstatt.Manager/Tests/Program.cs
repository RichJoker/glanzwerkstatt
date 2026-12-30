using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Glanzwerkstatt.Manager;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        var temp = Directory.CreateTempSubdirectory("Glanzwerkstatt-Test-");
        try
        {
            var app = new App();
            app.InitializeComponent();
            var window = new MainWindow();
            Click(window.SignIn);
            var view = (Dashboard)window.Content;
            var editor = view.Editor;
            Check(editor.LoadDraft(temp.FullName), "Entwurf öffnen");
            CheckEditor(view, editor, temp.FullName);
            Click(view.SignOut);
            Check(window.Content == window.Login, "Abmelden");
            window.Close();
            Console.WriteLine("Alle Editorprüfungen erfolgreich.");
        }
        finally
        {
            foreach (var file in temp.GetFiles()) file.Delete();
            temp.Delete();
        }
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
        Check(ApplicationCommands.Save.CanExecute(null, editor.NameBox), "Speicherbefehl verfügbar");
        ApplicationCommands.Save.Execute(null, editor.NameBox);
        Check(!editor.IsDirty, "Speichern");

        var saved = data.Reload();
        Check(saved[Area.Pages][0].Title == "Neue Überschrift" && saved[Area.Prices][0].Price == "ab 75 €", "Texte und Preise");
        var banner = saved[Area.Banners][0];
        Check(banner.Title == "Aktion" && banner.Palette == 2 && banner.Start?.Year == 2027 && banner.Enabled, "Banner");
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

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Check(bool success, string action)
    {
        if (!success) throw new InvalidOperationException(action);
    }
}
