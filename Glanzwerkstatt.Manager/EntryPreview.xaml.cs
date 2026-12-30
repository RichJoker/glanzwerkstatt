using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

public partial class EntryPreview : UserControl
{
    private static readonly (string Paper, string Ink, string Accent)[] Themes =
    [
        ("#16171A", "#FFF8EB", "#ECCA88"), ("#ECCA88", "#1B160D", "#211B12"),
        ("#642736", "#FFF8EB", "#FFF8EB"), ("#154A52", "#FFFFFF", "#FFFFFF")
    ];

    public EntryPreview()
    {
        InitializeComponent();
        SizeChanged += (_, e) => ExtraShade.Visibility = e.NewSize.Width < 465 ? Visibility.Visible : Visibility.Collapsed;
    }

    private static Brush ColorBrush(string value) => (Brush)new BrushConverter().ConvertFromString(value)!;

    internal void Present(Area area, ContentEntry item, BitmapSource? image, bool expanded = false)
    {
        DataContext = item;
        bool banner = area == Area.Banners;
        bool popup = area == Area.Popups;
        bool gallery = area == Area.Gallery;
        bool campaign = banner || popup;
        Photo.Visibility = gallery ? Visibility.Visible : Visibility.Collapsed;
        Backdrop.Visibility = Shadow.Visibility = Surface.Visibility = gallery ? Visibility.Collapsed : Visibility.Visible;
        Photograph.Source = gallery ? image : null;
        Photograph.MaxHeight = expanded ? 650 : 236;
        PhotoInfo.Text = (item.IsVideo ? "Video · Vorschaubild" : "Foto") + "  ·  " + Path.GetFileName(item.Source);
        PopupImage.Visibility = popup && image != null ? Visibility.Visible : Visibility.Collapsed;
        PopupImage.Source = popup ? image : null;
        PopupImage.MaxHeight = expanded ? 360 : 100;
        Stage.MinHeight = expanded ? 420 : 206;
        Surface.Padding = new Thickness(expanded ? 35 : 22, expanded ? 29 : 16, expanded ? 35 : 22, expanded ? 29 : 16);
        Surface.VerticalAlignment = banner ? VerticalAlignment.Top : VerticalAlignment.Center;
        Surface.Margin = popup ? new Thickness(18) : new Thickness();
        Surface.MaxWidth = popup ? 410 : double.PositiveInfinity;
        Surface.CornerRadius = banner ? new CornerRadius(8, 8, 0, 0) : new CornerRadius(8);
        var theme = Themes[Math.Clamp(item.Palette, 0, Themes.Length - 1)];
        Surface.Background = campaign ? ColorBrush(theme.Paper) : Brushes.Transparent;
        Surface.SetValue(TextElement.ForegroundProperty, ColorBrush(theme.Ink));
        Action.Background = ColorBrush(theme.Accent);
        ActionText.Foreground = ColorBrush(theme.Paper);
        PreviewTitle.FontSize = expanded ? 40 : campaign ? 26 : 32;
        PreviewTitle.MaxHeight = expanded ? double.PositiveInfinity : 78;
        ActionText.MaxHeight = expanded ? double.PositiveInfinity : 38;
        Copy.MaxHeight = expanded ? double.PositiveInfinity : 59;
        Copy.MaxWidth = expanded ? 610 : 350;
        Copy.HorizontalAlignment = HorizontalAlignment.Left;
        UpdateText(item);
    }

    internal void UpdateText(ContentEntry item)
    {
        Action.Visibility = item.Label == "" ? Visibility.Collapsed : Visibility.Visible;
        Copy.Visibility = item.Body == "" ? Visibility.Collapsed : Visibility.Visible;
        PriceTag.Visibility = item.Price == "" ? Visibility.Collapsed : Visibility.Visible;
    }
}
