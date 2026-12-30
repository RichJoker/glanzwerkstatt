using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

public partial class ContentEditor : UserControl
{
    internal Draft? Data { get; private set; }
    internal bool IsDirty { get; private set; }
    internal event EventHandler? Saved;
    internal event EventHandler? Discarded;
    private Area area;
    private List<ContentEntry> Items => Data![area];
    private readonly Dictionary<Area, ContentEntry> selections = new();
    private readonly HashSet<Area> changed = new();
    private ContentEntry? current;
    internal bool TargetsGallery => area == Area.Gallery ||
        (area is Area.Pages or Area.Banners or Area.Popups && (current?.Group == "Galerie" || current?.Key == "p30"));
    private BitmapSource? picture;
    private bool narrow;
    private bool showList;
    private bool refreshing;

    public ContentEditor() => InitializeComponent();

    private static Visibility When(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    private void Error(string text, Exception ex) =>
        MessageBox.Show(Window.GetWindow(this), text + "\n\n" + ex.Message, "Glanzwerkstatt Manager",
                        MessageBoxButton.OK, MessageBoxImage.Warning);

    internal bool LoadDraft(string? directory = null)
    {
        try { Data ??= new Draft(directory); }
        catch (Exception ex)
        {
            Error("Der lokale Entwurf konnte nicht geöffnet werden. Die Datei bleibt unverändert.", ex);
            return false;
        }
        return true;
    }

    internal bool Open(Area next, string heading)
    {
        if (!LoadDraft()) return false;
        area = next;
        SectionName.Text = heading;
        bool gallery = area == Area.Gallery;
        bool promo = area is Area.Banners or Area.Popups;
        AddLabel.Text = area switch
        {
            Area.Pages => "Text hinzufügen", Area.Prices => "Preis hinzufügen", Area.Gallery => "Bilder hinzufügen",
            Area.Banners => "Banner erstellen", _ => "Pop-up erstellen"
        };
        NameLabel.Content = gallery || area == Area.Prices ? "Bezeichnung" : "Überschrift";
        GroupLabel.Content = promo ? "Anzeigen auf" : gallery ? "Kategorie" : "Bereich";
        GroupLabel.Target = promo ? TargetPage : GroupBox;
        GroupBox.Visibility = When(!promo);
        VisibleCheck.Content = promo ? "Aktiv" : "Sichtbar";
        PriceFields.Visibility = When(area == Area.Prices);
        Links.Visibility = BodyFields.Visibility = When(!gallery);
        Campaign.Visibility = TargetPage.Visibility = When(promo);
        PopupFields.Visibility = When(area == Area.Popups);
        showList = false;
        Refresh(selections.GetValueOrDefault(area), clearSearch: true);
        ShowStatus(IsDirty);
        return true;
    }

    private void Refresh(ContentEntry? select, bool clearSearch = false)
    {
        refreshing = true;
        if (clearSearch) Search.Clear();
        var query = Search.Text.Trim();
        var rows = Items.Where(item => query.Length == 0 ||
            string.Join(" ", item.ListTitle, item.Group, item.Body, item.Alt, item.Price, item.Label, item.Source)
                .Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Entries.ItemsSource = rows;
        Entries.SelectedItem = select != null && rows.Contains(select) ? select : rows.FirstOrDefault();
        Total.Text = query.Length == 0 ? (rows.Count == 1 ? "1 Eintrag" : $"{rows.Count} Einträge")
            : $"{rows.Count} von {Items.Count} Einträgen";
        EmptyMessage.Text = Items.Count == 0 ? "Noch keine Einträge." : "Keine Treffer. Ändere den Suchbegriff.";
        refreshing = false;
        SelectItem();
        if (current != null) Entries.ScrollIntoView(current);
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = When(Search.Text.Length == 0);
        if (refreshing || Data == null) return;
        Refresh(current);
        if (narrow) SetLayout(true);
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!refreshing) SelectItem();
    }

    private void SelectItem()
    {
        if (current != null) current.PropertyChanged -= EntryChanged;
        current = Entries.SelectedItem as ContentEntry;
        Details.DataContext = current;
        Details.Visibility = When(current != null);
        EmptyMessage.Visibility = When(current == null);
        SetLayout(current == null || showList);
        if (current == null)
        {
            Preview.DataContext = null;
            picture = null;
            return;
        }
        selections[area] = current;
        int index = Items.IndexOf(current);
        Up.IsEnabled = index > 0 && Search.Text.Trim().Length == 0;
        Down.IsEnabled = index < Items.Count - 1 && Search.Text.Trim().Length == 0;
        current.PropertyChanged += EntryChanged;
        LoadPicture();
        FormScroll.ScrollToTop();
    }

    private void EntryChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (current == null) return;
        MarkChanged();
        if (e.PropertyName == nameof(ContentEntry.Image)) LoadPicture();
        else if (e.PropertyName == nameof(ContentEntry.Palette)) Preview.Present(area, current, picture);
        else Preview.UpdateText(current);
    }

    private void LoadPicture()
    {
        if (current == null) return;
        try { picture = Data!.Preview(current); }
        catch (Exception ex)
        {
            picture = current.Thumbnail;
            Error("Die große Bildvorschau ist nicht verfügbar.", ex);
        }
        bool popup = area == Area.Popups;
        ImageActions.Visibility = When(popup || (area == Area.Gallery && !current.IsVideo));
        AltFields.Visibility = When(area == Area.Gallery || (popup && picture != null));
        ReplaceButton.Content = picture == null ? "Bild hinzufügen" : "Bild ersetzen";
        ClearButton.Visibility = When(popup && picture != null);
        Preview.Present(area, current, picture);
    }

    private void AddEntry(object sender, RoutedEventArgs e)
    {
        if (area == Area.Gallery)
        {
            ImportPictures(null);
            return;
        }
        var entry = new ContentEntry
        {
            Key = Guid.NewGuid().ToString("N"),
            Group = area switch
            {
                Area.Banners or Area.Popups => "Alle Seiten",
                Area.Prices => current?.Group ?? "Pakete",
                _ => current?.Group ?? "Startseite"
            },
            Enabled = area is not (Area.Banners or Area.Popups)
        };
        Items.Add(entry);
        MarkChanged();
        Refresh(entry, clearSearch: true);
        SetLayout(false);
        NameBox.Focus();
    }

    private void ReplaceImage(object sender, RoutedEventArgs e)
    {
        if (current != null) ImportPictures(current);
    }

    private void ImportPictures(ContentEntry? replace)
    {
        var dialog = new OpenFileDialog
        {
            Title = replace == null ? "Bilder auswählen" : "Bild auswählen",
            Filter = "Bilder (*.jpg, *.jpeg, *.png, *.webp)|*.jpg;*.jpeg;*.png;*.webp",
            Multiselect = replace == null
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        ContentEntry? first = null;
        foreach (var filename in dialog.FileNames)
        {
            try
            {
                var item = replace ?? new ContentEntry { Key = Guid.NewGuid().ToString("N"), Group = "Galerie", Title = Path.GetFileNameWithoutExtension(filename) };
                Data!.ImportImage(item, filename);
                if (replace == null) Items.Add(item);
                first ??= item;
            }
            catch (Exception ex) { Error($"„{Path.GetFileName(filename)}“ konnte nicht als Bild geladen werden.", ex); }
        }
        if (first == null) return;
        MarkChanged();
        Refresh(first, clearSearch: true);
        SetLayout(false);
    }

    private void ClearImage(object sender, RoutedEventArgs e)
    {
        if (current == null) return;
        current.Thumbnail = null;
        current.Source = current.Alt = current.Image = "";
    }

    private void DeleteEntry(object sender, RoutedEventArgs e)
    {
        if (current == null) return;
        var answer = MessageBox.Show(Window.GetWindow(this), $"„{current.ListTitle}“ aus dem lokalen Entwurf entfernen?",
            "Eintrag entfernen", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;
        int index = Items.IndexOf(current);
        Items.RemoveAt(index);
        selections.Remove(area);
        MarkChanged();
        Refresh(Items.Count > 0 ? Items[Math.Min(index, Items.Count - 1)] : null);
    }

    private void MoveEntry(object sender, RoutedEventArgs e)
    {
        if (current == null) return;
        int index = Items.IndexOf(current);
        int target = index + (sender == Up ? -1 : 1);
        if (target < 0 || target >= Items.Count || Search.Text.Trim().Length > 0) return;
        Items.RemoveAt(index);
        Items.Insert(target, current);
        MarkChanged();
        Refresh(current);
    }

    private void ExpandPreview(object sender, RoutedEventArgs e)
    {
        if (current == null) return;
        var owner = Window.GetWindow(this);
        var preview = new EntryPreview { Margin = new Thickness(20) };
        preview.Present(area, current, picture, expanded: true);
        var window = new Window
        {
            Owner = owner, Title = "Lokale Vorschau – " + current.ListTitle,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = Math.Min(980, owner.ActualWidth), Height = Math.Min(790, owner.ActualHeight),
            MinWidth = 320, MinHeight = 350, Background = owner.Background, Foreground = owner.Foreground,
            Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = preview }
        };
        window.KeyDown += (_, args) => { if (args.Key == Key.Escape) window.Close(); };
        window.ShowDialog();
    }

    private void MarkChanged()
    {
        changed.Add(area);
        ShowStatus(true);
    }

    private void ShowStatus(bool dirty)
    {
        IsDirty = dirty;
        if (!dirty) changed.Clear();
        Status.Text = dirty ? "Ungespeichert" : Data?.SavedAt is { } time
            ? $"Lokal gespeichert · {time:HH:mm}" : "Lokaler Entwurf";
        Status.Foreground = (System.Windows.Media.Brush)FindResource(dirty ? "Gold" : "Secondary");
        RevertButton.IsEnabled = dirty;
    }

    private void SaveClick(object sender, RoutedEventArgs e) => Save();

    internal bool Save()
    {
        if (Data == null) return true;
        // Let the date picker commit keyboard input even when saving via Ctrl+S.
        if (StartDate.IsKeyboardFocusWithin || EndDate.IsKeyboardFocusWithin) SaveButton.Focus();
        foreach (var kind in new[] { Area.Banners, Area.Popups })
        {
            var invalid = Data[kind].FirstOrDefault(i => i.Start > i.End);
            if (invalid == null) continue;
            var section = kind == Area.Banners ? "Banner" : "Pop-ups";
            MessageBox.Show(Window.GetWindow(this), $"Bei „{invalid.ListTitle}“ unter „{section}“ liegt das Ende vor dem Start. Bitte ändere die Daten.",
                            "Zeitraum prüfen", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        try
        {
            Data.Save(changed.Count switch
            {
                0 => "Entwurf gespeichert",
                1 => changed.Single() switch
                {
                    Area.Pages => "Seiteninhalte gespeichert",
                    Area.Prices => "Pakete und Preise gespeichert",
                    Area.Gallery => "Galerie gespeichert",
                    Area.Banners => "Banner gespeichert",
                    _ => "Pop-ups gespeichert"
                },
                _ => $"{changed.Count} Bereiche gespeichert"
            });
            ShowStatus(false);
            Saved?.Invoke(this, EventArgs.Empty);
            return true;
        }
        catch (Exception ex)
        {
            Error("Der Entwurf konnte nicht lokal gespeichert werden. Deine Änderungen bleiben im Fenster erhalten.", ex);
            return false;
        }
    }

    private void Revert(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this), "Ungespeicherte Änderungen in allen Bereichen verwerfen?",
            "Entwurf neu laden", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { Data = Data!.Reload(); }
        catch (Exception ex) { Error("Der letzte Stand konnte nicht geladen werden.", ex); return; }
        RefreshDraft();
        Discarded?.Invoke(this, EventArgs.Empty);
    }

    internal void RefreshDraft()
    {
        selections.Clear();
        showList = false;
        Refresh(null, clearSearch: true);
        ShowStatus(false);
    }

    internal bool ConfirmLeave()
    {
        if (!IsDirty) return true;
        return MessageBox.Show(Window.GetWindow(this),
            "Änderungen in allen Bereichen lokal speichern?\nMit „Nein“ verwirfst du die ungespeicherten Änderungen.",
            "Ungespeicherte Änderungen", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes) switch
        {
            MessageBoxResult.Yes => Save(),
            MessageBoxResult.No => DiscardOnClose(),
            _ => false
        };
    }

    private bool DiscardOnClose()
    {
        if (Data == null || !Directory.Exists(Path.Combine(Data.Folder, "Vorschau"))) return true;
        try { LocalWebsite.Generate(Data.Reload(), preview: true); }
        catch (Exception ex) { Error("Die Browser-Vorschau konnte nicht zurückgesetzt werden.", ex); }
        return true;
    }

    private void ShowLibrary(object sender, RoutedEventArgs e)
    {
        SetLayout(true);
        Search.Focus();
    }

    private void ChooseEntry(object sender, MouseButtonEventArgs e)
    {
        if (narrow && current != null && e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(Entries, source) is ListBoxItem) SetLayout(false);
    }

    private void ChooseByKey(object sender, KeyEventArgs e)
    {
        if (!narrow || current == null || e.Key != Key.Enter) return;
        SetLayout(false);
        NameBox.Focus();
        e.Handled = true;
    }

    private void SetLayout(bool list)
    {
        showList = narrow && list;
        Library.Visibility = When(!narrow || showList);
        Workspace.Visibility = When(!showList);
        ShowList.Visibility = When(narrow);
        ListColumn.Width = showList
            ? new GridLength(1, GridUnitType.Star)
            : new GridLength(narrow ? 0 : Math.Clamp(ActualWidth * 0.30, 230, 330));
        Grid.SetColumnSpan(Library, showList ? 2 : 1);
        Library.Padding = new Thickness(0, 0, narrow ? 0 : 16, 0);
        Library.BorderThickness = new Thickness(0, 0, narrow ? 0 : 1, 0);
        Workspace.Margin = new Thickness(narrow ? 0 : 26, 0, 0, 0);
        ArrangeForm();
    }

    private void ResizeEditor(object sender, SizeChangedEventArgs e)
    {
        narrow = ActualWidth < 680;
        CanvasArea.Margin = narrow ? new Thickness(18) : new Thickness(36, 36, 36, 28);
        Header.Margin = new Thickness(0, 0, 0, narrow ? 14 : 24);
        SectionName.FontSize = narrow ? 24 : 28;
        bool splitHeader = ActualWidth < 615;
        Grid.SetRow(SaveRow, splitHeader ? 1 : 0);
        SaveRow.Margin = new Thickness(0, splitHeader ? 8 : 0, 0, 0);
        Headline.Margin = new Thickness(0, 0, splitHeader ? 0 : 338, 0);
        SetLayout(showList || current == null);
    }

    private void ResizeForm(object sender, SizeChangedEventArgs e) => ArrangeForm();

    private void ArrangeForm()
    {
        double width = Workspace.ActualWidth;
        ListCaption.Visibility = When(width >= 435);
        VisibleCheck.Tag = width < (narrow ? 342 : 300) ? "Small" : null;

        // Portrait photos sit next to their metadata. Give text previews the full width on laptops.
        bool sideBySide = width >= (area == Area.Gallery ? 540 : 890);
        double previewWidth = sideBySide ? Math.Round(width * 0.49) : 0;
        Preview.SetViewport(sideBySide, Workspace.ActualHeight);
        BodyBox.MinHeight = sideBySide ? 155 : 82;
        PreviewColumn.Width = new GridLength(previewWidth);
        Grid.SetColumnSpan(PreviewArea, sideBySide ? 1 : 2);
        PreviewArea.Margin = new Thickness(0, 0, sideBySide ? 24 : 0, 0);
        Grid.SetRow(Fields, sideBySide ? 0 : 1);
        Fields.Margin = new Thickness(0, sideBySide ? -14 : 0, 0, 0);

        double fieldWidth = width - previewWidth - 10;
        bool pairCategory = fieldWidth >= 470;
        CategoryWidth.Width = new GridLength(pairCategory ? fieldWidth * 0.38 : 0);
        Grid.SetRow(Category, pairCategory ? 0 : 1);
        Grid.SetColumn(Category, pairCategory ? 1 : 0);
        Category.Margin = new Thickness(pairCategory ? 14 : 0, 0, 0, 0);
        bool single = fieldWidth < 395;
        Links.Columns = Dates.Columns = single ? 1 : 2;
        ActionText.Margin = FromPanel.Margin = new Thickness(0, 0, single ? 0 : 14, 0);
    }
}
