using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Glanzwerkstatt.Manager;

public partial class Dashboard : UserControl
{
    public Dashboard()
    {
        InitializeComponent();
        ResetPage.DraftReplaced += (_, _) =>
        {
            Editor.RefreshDraft();
            UpdateCounts();
        };
        Home.IsChecked = true;
        Loaded += (_, _) =>
        {
            if (Editor.LoadDraft()) UpdateCounts();
        };
    }

    private void Navigate(object sender, RoutedEventArgs e)
    {
        var link = (RadioButton)sender;
        ResetPage.Visibility = Visibility.Collapsed;
        if (link == Home)
        {
            Editor.Visibility = Visibility.Collapsed;
            Overview.Visibility = Visibility.Visible;
            UpdateCounts();
            return;
        }

        if (link == Settings)
        {
            if (!Editor.LoadDraft())
            {
                Home.IsChecked = true;
                return;
            }
            Overview.Visibility = Editor.Visibility = Visibility.Collapsed;
            ResetPage.Open(Editor.Data!);
            ResetPage.Visibility = Visibility.Visible;
            return;
        }

        if (!Editor.Open(Enum.Parse<Area>(link.Name), (string)link.Content))
        {
            Home.IsChecked = true;
            return;
        }
        Overview.Visibility = Visibility.Collapsed;
        Editor.Visibility = Visibility.Visible;
    }

    private void UpdateCounts()
    {
        if (Editor.Data is not { } data) return;
        PackageCount.Text = data[Area.Prices].Count(i => i.Enabled && i.Group == "Pakete").ToString();
        PhotoCount.Text = data[Area.Gallery].Count(i => i.Enabled && !i.IsVideo).ToString();
        VideoCount.Text = data[Area.Gallery].Count(i => i.Enabled && i.IsVideo).ToString();
    }

    private void CanSaveDraft(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = Editor?.IsDirty == true;
    private void SaveDraft(object sender, ExecutedRoutedEventArgs e) => Editor.Save();

    private void UpdateLayoutForSize(object sender, SizeChangedEventArgs e)
    {
        var rail = ActualWidth < 950;
        var compact = ActualWidth < 660;
        var stacked = ActualWidth < 760;
        var shortWindow = ActualHeight < 698;
        Sidebar.Width = rail ? 77 : 228;
        LogoArea.Height = shortWindow ? 70 : 102;
        SiteSection.Visibility = FileSection.Visibility = rail || shortWindow ? Visibility.Collapsed : Visibility.Visible;

        Page.Margin = compact ? new Thickness(16, 16, 16, 28) : new Thickness(40, 26, 40, 36);
        Title.FontSize = compact ? 32 : 45;
        DateLabel.Text = compact ? "" : " · Stand 30.12.2026";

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
