using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Glanzwerkstatt.Manager;

public partial class Dashboard : UserControl
{
    public Dashboard()
    {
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
            ResetPage.Open(Editor.Data!);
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

    private void UpdateCounts()
    {
        if (Editor.Data is not { } data) return;
        PackageCount.Text = data[Area.Prices].Count(i => i.Enabled &&
            i.Group.Trim().Equals("Pakete", StringComparison.OrdinalIgnoreCase)).ToString();
        PhotoCount.Text = data[Area.Gallery].Count(i => i.Enabled && !i.IsVideo).ToString();
        VideoCount.Text = data[Area.Gallery].Count(i => i.Enabled && i.IsVideo).ToString();
        UpdateDate();
        History.ItemsSource = data.History.Count == 0 && data.SavedAt is { } time
            ? new[] { new Draft.Activity(time, "Entwurf gespeichert") } : data.History;
        NoActivity.Visibility = History.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(data.Folder)!);
            long total = drive.TotalSize, free = drive.AvailableFreeSpace;
            double fraction = (total - free) / (double)total;
            double angle = Math.Clamp(fraction, 0, 0.99999) * Math.Tau;
            var end = new Point(69 + 64 * Math.Sin(angle), 69 - 64 * Math.Cos(angle));
            var arc = new ArcSegment(end, new Size(64, 64), 0, fraction > 0.5, SweepDirection.Clockwise, true);
            StorageArc.Data = new PathGeometry([new PathFigure(new Point(69, 5), [arc], false)]);
            StoragePercent.Text = $"{fraction * 100:F0} %";
            StorageUsed.Text = $"{drive.Name.TrimEnd('\\')}  ·  {(total - free) / 1e9:N1} von {total / 1e9:N1} GB";
            StorageFree.Text = $"{free / 1e9:N1} GB frei";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            StorageArc.Data = null;
            StoragePercent.Text = "–";
            StorageUsed.Text = "Laufwerk nicht verfügbar";
            StorageFree.Text = "";
        }
    }

    private void UpdateDate() => DateLabel.Text = ActualWidth < 660 ? ""
        : Editor.IsDirty ? " · Ungespeichert"
        : Editor.Data?.SavedAt is { } time ? $" · {time:dd.MM.yyyy HH:mm}" : " · Originalstand";

    private void CanSaveDraft(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = Editor?.IsDirty == true;
    private void SaveDraft(object sender, ExecutedRoutedEventArgs e) => Editor.Save();

    private void UpdateLayoutForSize(object sender, SizeChangedEventArgs e)
    {
        var rail = ActualWidth < 950;
        var compact = ActualWidth < 660;
        var stacked = ActualWidth < 760;
        var shortWindow = ActualHeight < 700;
        Sidebar.Width = rail ? 77 : 228;
        LogoArea.Height = shortWindow ? 70 : 88;
        SiteSection.Visibility = FileSection.Visibility = rail || shortWindow ? Visibility.Collapsed : Visibility.Visible;

        Page.Margin = compact ? new Thickness(16, 16, 16, 28) : new Thickness(40, 26, 40, 36);
        Title.FontSize = compact ? 32 : 45;
        UpdateDate();

        var siteWidth = ActualWidth - Sidebar.Width - Page.Margin.Left - Page.Margin.Right;
        Site.Height = Math.Clamp(Math.Min(siteWidth * 0.3, ActualHeight - 460), 220, 320);
        SiteContent.Margin = compact ? new Thickness(16, 24, 16, 24) : new Thickness(32, 30, 32, 30);
        PhotoShade.Opacity = Math.Clamp((800 - siteWidth) / 320, 0, 1);
        Metrics.Width = Math.Min(Math.Max(siteWidth - 32, 0), Math.Clamp(siteWidth * 0.46, 300, 400));

        StorageColumn.Width = new GridLength(stacked ? 0 : 0.55, GridUnitType.Star);
        Grid.SetRow(Storage, stacked ? 1 : 0);
        Grid.SetColumn(Storage, stacked ? 0 : 1);
        Changes.Margin = stacked ? new Thickness(0, 0, 0, 15) : new Thickness(0, 0, 36, 0);
        Storage.BorderThickness = stacked ? new Thickness(0, 1, 0, 0) : new Thickness(1, 0, 0, 0);
        Storage.Padding = stacked ? new Thickness(0, 26, 0, 0) : new Thickness(36, 0, 0, 0);
    }
}
