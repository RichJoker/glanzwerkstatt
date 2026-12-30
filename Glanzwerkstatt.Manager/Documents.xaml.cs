using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using MySqlConnector;

namespace Glanzwerkstatt.Manager;

public partial class Documents : UserControl
{
    private DocumentStore store = null!;
    private StoredDocument[] files = [];
    private StoredDocument? renaming;
    private bool exporting;

    public Documents()
    {
        InitializeComponent();
        Unloaded += (_, _) => store?.ReleasePreviews();
    }

    internal void Open(bool scan, string folder)
    {
        store = new DocumentStore(Path.Combine(folder, "Dokumente"));
        Title.Text = scan ? "Scannen" : "Ablage";
        Prompt.Text = scan ? "Eine Seite scannen" : "Deine Ablage ist noch leer";
        Instruction.Text = scan
            ? "Lege ein Blatt ein und wähle deinen Scanner im Windows-Dialog aus. Die App speichert die Seite als JPEG."
            : "Importiere Rechnungen und Belege als PDF, JPEG oder PNG. Hier findest du auch deine Scans.";
        ScanPage.Visibility = scan ? Visibility.Visible : Visibility.Collapsed;
        ImportFiles.Style = (Style)FindResource(scan ? "ActionButton" : "GoldButton");
        Illustration.ContentTemplate = (DataTemplate)FindResource(scan ? "ScannerIllustration" : "FolderIllustration");
        DocumentSearch.Clear();
        Reload();
        Scroll.ScrollToTop();
    }

    private void Reload(string message = "")
    {
        RenamePanel.Visibility = Visibility.Collapsed;
        renaming = null;
        try { files = store.Files(); }
        catch (Exception ex)
        {
            files = [];
            message = "Die Ablage konnte nicht gelesen werden. " + Detail(ex);
        }
        OpenFolder.IsEnabled = !exporting && files.Length > 0;
        Report(message);
        Filter();
        ArrangeTools();
    }

    private static string Detail(Exception ex) => ex is MySqlException
        ? "Prüfe die lokale MySQL-Verbindung und aktualisiere die Ablage."
        : ex.Message;

    private void Report(string message)
    {
        Feedback.Text = message;
        Feedback.Visibility = message.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RefreshList(object sender, RoutedEventArgs e) => Reload();
    private void SearchChanged(object sender, TextChangedEventArgs e) => Filter();

    private void Filter()
    {
        string search = DocumentSearch.Text.Trim();
        SearchHint.Visibility = DocumentSearch.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        var matches = files.Where(f => f.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToArray();
        DocumentList.ItemsSource = matches;
        Count.Text = search.Length > 0 ? $"{matches.Length} von {files.Length} gefunden"
            : files.Length switch { 0 => "Dokumente", 1 => "1 Dokument", _ => $"{files.Length} Dokumente" };
        Empty.Visibility = matches.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Import(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Dokumente importieren",
            Filter = "Dokumente (*.pdf, *.jpg, *.jpeg, *.png)|*.pdf;*.jpg;*.jpeg;*.png",
            Multiselect = true
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;

        ImportFiles.IsEnabled = false;
        Report("Dateien werden importiert …");
        int imported = 0;
        string? failure = null;
        foreach (string source in dialog.FileNames)
        {
            try
            {
                await Task.Run(() => store.Import(source));
                imported++;
            }
            catch (Exception ex) { failure ??= $"{Path.GetFileName(source)} konnte nicht importiert werden. {Detail(ex)}"; }
        }
        ImportFiles.IsEnabled = true;
        if (imported > 0) DocumentSearch.Clear();
        Reload($"{imported} von {dialog.FileNames.Length} importiert. {failure}".Trim());
    }

    private static byte[]? AcquirePage()
    {
        const string jpeg = "{B96B3CAE-0728-11D3-9D7B-0000F81EF32E}";
        var type = Type.GetTypeFromProgID("WIA.CommonDialog") ?? throw new NotSupportedException();
        dynamic? dialog = null, image = null, vector = null;
        try
        {
            dialog = Activator.CreateInstance(type) ?? throw new NotSupportedException();
            // Scanner only, use Windows UI and return null when the user cancels.
            image = dialog.ShowAcquireImage(1, 0, 0, jpeg, true, true, false);
            if (image == null) return null;
            vector = image.FileData;
            return (byte[])vector.BinaryData;
        }
        finally
        {
            foreach (object? item in new object?[] { vector, image, dialog })
                if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item);
        }
    }

    private void Acquire(object sender, RoutedEventArgs e)
    {
        byte[]? data;
        try { data = AcquirePage(); }
        catch (Exception)
        {
            Report("Der Scan konnte nicht gestartet werden. Prüfe die Verbindung und den Windows-Scannertreiber (WIA) oder importiere die Datei mit „Importieren“.");
            return;
        }
        if (data == null) { Report("Scan abgebrochen."); return; }
        try
        {
            var file = store.SaveScan(data);
            DocumentSearch.Clear();
            Reload($"„{file.Name}“ wurde in der Ablage gespeichert.");
        }
        catch (Exception ex) { Report("Der Scan konnte nicht gespeichert werden. " + Detail(ex)); }
    }

    private static void Launch(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, Verb = "open" })?.Dispose();

    private async void ShowFolder(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this),
            "Alle Dokumente in einen neuen Ordner im Windows-Profil kopieren? Die exportierten Dateien bleiben erhalten, auch wenn du die Dokumente aus der Ablage löschst.",
            "Ablage exportieren", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
            != MessageBoxResult.Yes) return;

        exporting = true;
        OpenFolder.IsEnabled = false;
        Report("Dokumente werden exportiert …");
        string? path = null;
        try
        {
            path = await Task.Run(store.Folder);
            Launch(path);
            Report($"Lokale Kopien gespeichert in {path}");
        }
        catch (Exception ex)
        {
            Report(path == null ? "Export fehlgeschlagen. " + Detail(ex)
                                : $"Die Kopien liegen in {path}. Der Ordner konnte nicht geöffnet werden.");
        }
        finally
        {
            exporting = false;
            OpenFolder.IsEnabled = files.Length > 0;
        }
    }

    private void OpenDocument(object sender, RoutedEventArgs e)
    {
        var file = (StoredDocument)((Button)sender).DataContext;
        try
        {
            Launch(store.OpenPath(file));
            Report("Du öffnest eine temporäre Kopie. Änderungen daran werden nicht in die Ablage übernommen.");
        }
        catch (Exception ex) { Reload("Öffnen fehlgeschlagen. " + Detail(ex)); }
    }

    private void BeginRename(object sender, RoutedEventArgs e)
    {
        renaming = (StoredDocument)((Button)sender).DataContext;
        NewName.Text = Path.GetFileNameWithoutExtension(renaming.Name);
        RenamePanel.Visibility = Visibility.Visible;
        NewName.Focus();
        NewName.SelectAll();
        NewName.BringIntoView();
    }

    private void CancelRename(object sender, RoutedEventArgs e)
    {
        renaming = null;
        RenamePanel.Visibility = Visibility.Collapsed;
        Report("");
    }

    private void ApplyRename(object sender, RoutedEventArgs e)
    {
        if (renaming == null) return;
        try
        {
            var renamed = store.Rename(renaming, NewName.Text);
            DocumentSearch.Clear();
            Reload($"Als „{renamed.Name}“ gespeichert.");
        }
        catch (Exception ex) { Report("Umbenennen fehlgeschlagen. " + Detail(ex)); }
    }

    private void RenameKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) ApplyRename(sender, e);
        else if (e.Key == Key.Escape) CancelRename(sender, e);
        else return;
        e.Handled = true;
    }

    private void Delete(object sender, RoutedEventArgs e)
    {
        var file = (StoredDocument)((Button)sender).DataContext;
        if (MessageBox.Show(Window.GetWindow(this), $"„{file.Name}“ endgültig aus der lokalen Ablage löschen?",
                "Dokument löschen", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            != MessageBoxResult.Yes) return;
        try { store.Delete(file); Reload("Dokument aus der Ablage gelöscht."); }
        catch (Exception ex) { Reload("Löschen fehlgeschlagen. " + Detail(ex)); }
    }

    private void ResizePage(object sender, SizeChangedEventArgs e)
    {
        bool compact = ActualWidth < 590;
        Page.Margin = new Thickness(compact ? 18 : 36);
        Title.FontSize = compact ? 24 : 28;
        FolderLabel.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        OpenFolder.Padding = compact ? new Thickness(0) : new Thickness(16, 8, 16, 8);
        ArrangeTools();
    }

    private void ArrangeTools()
    {
        bool empty = files.Length == 0;
        bool scan = ScanPage.Visibility == Visibility.Visible;
        bool toolbar = !empty && !scan && ActualWidth >= 450;
        Search.Visibility = Library.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        Body.VerticalAlignment = empty ? VerticalAlignment.Center : VerticalAlignment.Top;
        Intro.Visibility = scan || empty ? Visibility.Visible : Visibility.Collapsed;
        Artwork.Height = !empty ? 78 : ActualHeight < 600 ? 90 : 140;
        Grid.SetRow(Actions, toolbar ? 3 : 1);
        Grid.SetColumn(Actions, toolbar ? 1 : 0);
        Grid.SetColumnSpan(Actions, toolbar ? 1 : 2);
        Grid.SetColumnSpan(Search, toolbar ? 1 : 2);
        Actions.Margin = new Thickness(toolbar ? 14 : 0, 20, 0, 0);
        Actions.HorizontalAlignment = scan || empty ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        var padding = ActualWidth < 380 ? new Thickness(9,8,9,8) : new Thickness(16,8,16,8);
        ScanPage.Padding = ImportFiles.Padding = padding;
        Feedback.TextAlignment = empty ? TextAlignment.Center : TextAlignment.Left;
    }
}
