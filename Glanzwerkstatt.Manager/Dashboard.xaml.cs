using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Glanzwerkstatt.Manager;

public partial class Dashboard : UserControl
{
    private readonly string? signedInEmail;

    public Dashboard() : this(null) { }

    internal Dashboard(string? signedInEmail)
    {
        this.signedInEmail = signedInEmail;
        InitializeComponent();
        Editor.Saved += (_, _) => RefreshWebsite();
        Editor.Discarded += (_, _) => RefreshWebsite();
        ResetPage.DraftReplaced += (_, _) =>
        {
            Editor.RefreshDraft();
            RefreshWebsite();
        };
        Home.IsChecked = true;
        Loaded += (_, _) =>
        {
            if (Editor.LoadDraft()) RefreshWebsite();
        };
    }

    private void RefreshWebsite()
    {
        if (Editor.Data is not { } data) return;
        UpdateCounts();
        try
        {
            LocalWebsite.Generate(data);
            if (Directory.Exists(Path.Combine(data.Folder, "Vorschau")))
                LocalWebsite.Generate(data, preview: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this),
                "Die lokale Website konnte nicht aktualisiert werden. Der Entwurf bleibt erhalten.\n\n" + ex.Message,
                "Lokale Website", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenWebsiteClick(object sender, RoutedEventArgs e)
    {
        CloseMenu(sender, e);
        if (!Editor.LoadDraft()) return;
        try
        {
            string path = LocalWebsite.Generate(Editor.Data!, preview: Editor.IsDirty);
            if (Editor.Visibility == Visibility.Visible && Editor.TargetsGallery)
                path = Path.Combine(Path.GetDirectoryName(path)!, "galerie.html");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this), "Die lokale Website konnte nicht geöffnet werden.\n\n" + ex.Message,
                "Lokale Website", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Navigate(object sender, RoutedEventArgs e)
    {
        var link = (RadioButton)sender;
        if (IsLoaded && SystemParameters.ClientAreaAnimation)
            Workspace.BeginAnimation(OpacityProperty, new DoubleAnimation(0.65, 1, TimeSpan.FromMilliseconds(145))
            {
                FillBehavior = FillBehavior.Stop
            });
        ResetPage.Visibility = DocumentPage.Visibility = Overview.Visibility = Editor.Visibility = Visibility.Collapsed;
        if (link == Home)
        {
            Overview.Visibility = Visibility.Visible;
            UpdateCounts();
            return;
        }

        if (link == Files || link == Scan)
        {
            DocumentPage.Open(link == Scan, Editor.Data?.Folder ?? Draft.DefaultFolder);
            DocumentPage.Visibility = Visibility.Visible;
            return;
        }

        if (link == Settings)
        {
            if (!Editor.LoadDraft())
            {
                Home.IsChecked = true;
                return;
            }
            ResetPage.Open(Editor.Data!, signedInEmail);
            ResetPage.Visibility = Visibility.Visible;
            return;
        }

        if (!Editor.Open(Enum.Parse<Area>(link.Name), (string)link.Content))
        {
            Home.IsChecked = true;
            return;
        }
        Editor.Visibility = Visibility.Visible;
    }

    private sealed record GalleryTile(ContentEntry Entry, ImageSource? Picture);

    private static GalleryTile CreateTile(Draft draft, ContentEntry entry)
    {
        try { return new(entry, draft.Preview(entry)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new(entry, entry.Thumbnail);
        }
    }

    private void UpdateCounts()
    {
        if (Editor.Data is not { } data) return;
        var title = data[Area.Pages].FirstOrDefault(i => i.Key == "p0" && i.Enabled)?.Title;
        SiteTitle.Text = string.IsNullOrWhiteSpace(title) ? "GlanzWerkstatt Alzey" : title.Trim();
        SiteTitle.ToolTip = SiteTitle.Text;
        PackageCount.Text = data[Area.Prices].Count(i => i.Enabled &&
            i.Group.Trim().Equals("Pakete", StringComparison.OrdinalIgnoreCase)).ToString();
        PhotoCount.Text = data[Area.Gallery].Count(i => i.Enabled && !i.IsVideo).ToString();
        VideoCount.Text = data[Area.Gallery].Count(i => i.Enabled && i.IsVideo).ToString();
        var samples = data[Area.Gallery].Where(i => i.Enabled && i.Thumbnail != null)
            .OrderBy(i => i.IsVideo).Take(3).Select(i => CreateTile(data, i)).ToArray();
        Filmstrip.ItemsSource = samples;
        Filmstrip.Visibility = VisibleWhen(samples.Length > 0);
        EmptyGallery.Visibility = VisibleWhen(samples.Length == 0);

        SavedDot.Fill = (Brush)FindResource(Editor.IsDirty ? "Gold" : "PositiveBrush");
        DateLabel.Text = Editor.IsDirty ? "Ungespeichert" : data.SavedAt == null ? "Originalstand" : "Lokal gespeichert";
        DateLabel.ToolTip = data.SavedAt is { } saved ? $"Zuletzt gespeichert am {saved:dd.MM.yyyy} um {saved:HH:mm} Uhr"
            : "Lokaler Website-Stand";
        History.ItemsSource = data.History.Count == 0 && data.SavedAt is { } time
            ? new[] { new Draft.Activity(time, "Entwurf gespeichert") } : data.History;
        NoActivity.Visibility = VisibleWhen(History.Items.Count == 0);
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(data.Folder)!);
            long total = drive.TotalSize, free = drive.AvailableFreeSpace;
            double fraction = Math.Clamp((total - free) / (double)total, 0, 1);
            UsedSpace.Width = new GridLength(fraction, GridUnitType.Star);
            FreeSpace.Width = new GridLength(1 - fraction, GridUnitType.Star);
            StoragePercent.Text = $"{fraction * 100:F0} % belegt";
            StorageUsed.Text = $"Laufwerk {drive.Name.TrimEnd('\\')}";
            StorageFree.Text = $"{free / 1e9:N1} GB frei";
            Storage.ToolTip = $"{(total - free) / 1e9:N1} von {total / 1e9:N1} GB belegt";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            UsedSpace.Width = new GridLength(0);
            StorageUsed.Text = "Laufwerk nicht verfügbar";
            StoragePercent.Text = StorageFree.Text = "";
            Storage.ToolTip = null;
        }
    }

    private void EditStart(object sender, RoutedEventArgs e)
    {
        Pages.IsChecked = true;
        if (Editor.Data is { } draft) SelectEntry(draft[Area.Pages].FirstOrDefault(i => i.Key == "p0"));
    }

    private void ShowGallery(object sender, RoutedEventArgs e)
    {
        Gallery.IsChecked = true;
        SelectEntry((((Button)sender).DataContext as GalleryTile)?.Entry);
    }

    private void OpenMetric(object sender, RoutedEventArgs e)
    {
        string kind = (string)((Button)sender).Tag;
        if (kind == "Pages") { Pages.IsChecked = true; return; }
        if (kind == "Package")
        {
            Prices.IsChecked = true;
            SelectEntry(Editor.Data?[Area.Prices].FirstOrDefault(i =>
                i.Enabled && i.Group.Trim().Equals("Pakete", StringComparison.OrdinalIgnoreCase)));
            return;
        }
        Gallery.IsChecked = true;
        SelectEntry(Editor.Data?[Area.Gallery].FirstOrDefault(i => i.Enabled && i.IsVideo == (kind == "Video")));
    }

    private void SelectEntry(ContentEntry? entry)
    {
        if (entry == null || !Editor.Entries.Items.Contains(entry)) return;
        Editor.Entries.SelectedItem = entry;
        Editor.Entries.ScrollIntoView(entry);
    }

    private void CanSaveDraft(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = Editor?.IsDirty == true;
    private void SaveDraft(object sender, ExecutedRoutedEventArgs e) => Editor.Save();

    private bool compact;
    private static Visibility VisibleWhen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    private void ToggleMenu(object sender, RoutedEventArgs e)
    {
        Sidebar.Visibility = Scrim.Visibility = Visibility.Visible;
        Workspace.IsEnabled = CompactBar.IsEnabled = false;
        if (IsLoaded && SystemParameters.ClientAreaAnimation)
        {
            var slide = new TranslateTransform();
            Sidebar.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(-Sidebar.Width, 0, TimeSpan.FromMilliseconds(185))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                });
        }
        HideMenu.Focus();
    }

    private void CloseMenu(object sender, RoutedEventArgs e)
    {
        if (!compact || Scrim.Visibility != Visibility.Visible) return;
        Sidebar.Visibility = Scrim.Visibility = Visibility.Collapsed;
        Workspace.IsEnabled = CompactBar.IsEnabled = true;
        ShowMenu.Focus();
    }

    private void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || Scrim.Visibility != Visibility.Visible) return;
        CloseMenu(sender, e);
        e.Handled = true;
    }

    private void UpdateLayoutForSize(object sender, SizeChangedEventArgs e)
    {
        compact = ActualWidth < 680;
        bool rail = !compact && ActualWidth < 970;
        bool shortWindow = ActualHeight < 700;
        if (!compact)
        {
            Scrim.Visibility = Visibility.Collapsed;
            Workspace.IsEnabled = CompactBar.IsEnabled = true;
        }
        Sidebar.Width = compact ? 280 : rail ? 73 : 232;
        Sidebar.Visibility = VisibleWhen(!compact || Scrim.Visibility == Visibility.Visible);
        Gutter.Width = compact ? 0 : Sidebar.Width;
        CompactBar.Visibility = HideMenu.Visibility = VisibleWhen(compact);
        Wordmark.Visibility = VisibleWhen(!rail);
        Mark.Visibility = VisibleWhen(rail);
        LogoArea.Height = shortWindow ? 76 : 92;
        SiteSection.Visibility = FileSection.Visibility = VisibleWhen(!rail && !shortWindow);
        Home.Margin = SiteSection.Visibility == Visibility.Visible ? new Thickness() : new Thickness(0, 0, 0, 8);
        Files.Margin = FileSection.Visibility == Visibility.Visible ? new Thickness() : new Thickness(0, 8, 0, 0);

        Page.Margin = compact ? new Thickness(18, 19, 18, 26) : new Thickness(36, 31, 36, 19);
        Title.FontSize = compact ? 24 : 28;
        Heading.Margin = new Thickness(0, 0, 0, compact ? 18 : 24);
        double width = Math.Clamp(ActualWidth - Gutter.Width - Page.Margin.Left - Page.Margin.Right, 280, Page.MaxWidth);
        bool stacked = width < 664;
        Site.Height = Math.Clamp(Math.Min(width * 0.305, ActualHeight - 455), 238, 355);
        SiteContent.Margin = new Thickness(compact ? 22 : 34, 0, 0, 0);
        SiteContent.MaxWidth = compact ? width - 58 : width * 0.52;
        PhotoShade.Visibility = VisibleWhen(width < 610);
        SiteTitle.FontSize = Math.Clamp(Math.Min(width * 0.064, Site.Height * 0.22), 43, 69);
        SiteTitle.LineHeight = Math.Round(SiteTitle.FontSize * 0.94);
        SiteTitle.MaxHeight = SiteTitle.LineHeight * 2 + 3;
        PagesMark.Visibility = PackageMark.Visibility = PhotoMark.Visibility = VideoMark.Visibility = VisibleWhen(width >= 560);
        Details.Margin = new Thickness(0, compact ? 14 : 16, 0, 0);
        ChangesColumn.Width = new GridLength(stacked ? 0 : 1, GridUnitType.Star);
        Grid.SetRow(Changes, stacked ? 1 : 0);
        Grid.SetColumn(Changes, stacked ? 0 : 1);
        Photos.Margin = stacked ? new Thickness(0, 0, 0, 18) : new Thickness(0, 0, 38, 0);
        Filmstrip.Height = Math.Clamp(width * (stacked ? 0.3 : 0.157), 90, 163);
        bool splitMeter = width < 520;
        Grid.SetRow(Meter, splitMeter ? 1 : 0);
        Grid.SetColumn(Meter, splitMeter ? 0 : 1);
        Grid.SetColumnSpan(Meter, splitMeter ? 3 : 1);
        Meter.Margin = splitMeter ? new Thickness(0, 12, 0, 0) : new Thickness(18, 0, 18, 0);
    }
}
