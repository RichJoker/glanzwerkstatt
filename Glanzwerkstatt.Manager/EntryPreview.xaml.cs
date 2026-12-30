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

    private Area area;
    private bool expanded;
    private bool sideBySide;
    private double availableHeight;

    public EntryPreview()
    {
        InitializeComponent();
        SizeChanged += (_, args) =>
        {
            if (args.WidthChanged) ArrangePreview();
        };
    }

    private void RoundPhoto(object sender, SizeChangedEventArgs args)
    {
        var image = (Image)sender;
        image.Clip = new RectangleGeometry(new Rect(args.NewSize), 10, 10);
    }

    private static Brush ColorBrush(string value) => (Brush)new BrushConverter().ConvertFromString(value)!;

    internal void Present(Area area, ContentEntry item, BitmapSource? image, bool expanded = false)
    {
        this.area = area;
        this.expanded = expanded;
        DataContext = item;
        bool banner = area == Area.Banners;
        bool popup = area == Area.Popups;
        bool gallery = area == Area.Gallery;
        bool campaign = banner || popup;
        Photo.Visibility = gallery ? Visibility.Visible : Visibility.Collapsed;
        Backdrop.Visibility = Shadow.Visibility = Surface.Visibility = gallery ? Visibility.Collapsed : Visibility.Visible;
        Photograph.Source = gallery ? image : null;
        PhotoTitle.TextWrapping = PhotoInfo.TextWrapping = expanded ? TextWrapping.Wrap : TextWrapping.NoWrap;
        PhotoInfo.Text = (item.IsVideo ? "Video · Vorschaubild" : "Foto") + "  ·  " + Path.GetFileName(item.Source);
        PopupImage.Visibility = popup && image != null ? Visibility.Visible : Visibility.Collapsed;
        PopupImage.Background = popup && image != null ? new ImageBrush(image) { Stretch = Stretch.UniformToFill } : null;
        PopupImage.Height = expanded ? 320 : 140;

        Backdrop.Background = (Brush)FindResource(area == Area.Prices ? "Polish" : "Finish");
        Surface.VerticalAlignment = banner ? VerticalAlignment.Top : VerticalAlignment.Center;
        Surface.MaxWidth = popup ? 420 : double.PositiveInfinity;
        Surface.CornerRadius = banner ? new CornerRadius(12, 12, 0, 0) : new CornerRadius(10);
        var theme = Themes[Math.Clamp(item.Palette, 0, Themes.Length - 1)];
        Surface.Background = campaign ? ColorBrush(theme.Paper) : Brushes.Transparent;
        Surface.SetValue(TextElement.ForegroundProperty, ColorBrush(theme.Ink));
        Action.Background = ColorBrush(theme.Accent);
        ActionText.Foreground = ColorBrush(theme.Paper);
        PreviewTitle.FontFamily = banner ? FontFamily : (FontFamily)FindResource("Display");
        ActionText.MaxHeight = expanded ? double.PositiveInfinity : 38;
        PriceTag.MaxHeight = expanded ? double.PositiveInfinity : 54;
        ArrangePreview();
        UpdateText(item);
    }

    internal void SetViewport(bool sideBySide, double height)
    {
        this.sideBySide = sideBySide;
        availableHeight = height;
        ArrangePreview();
    }

    private void ArrangePreview()
    {
        bool gallery = area == Area.Gallery;
        bool popup = area == Area.Popups;
        bool compact = ActualWidth < 465;
        ExtraShade.Visibility = !gallery && (compact || popup) ? Visibility.Visible : Visibility.Collapsed;
        Stage.MinHeight = gallery ? 0 : expanded ? 420 : sideBySide ? 380 : 208;
        Photograph.MaxHeight = expanded ? 650 : sideBySide
            ? Math.Clamp(availableHeight - 184, 285, 660)
            : Math.Clamp(availableHeight * 0.55, 175, 340);
        Surface.Margin = popup ? new Thickness(compact ? 14 : 24) : new Thickness();
        ContentBlock.Margin = expanded ? new Thickness(32) : compact ? new Thickness(18, 16, 18, 16) : new Thickness(26, 19, 26, 19);
        PreviewTitle.FontSize = area == Area.Banners ? 17 : expanded || sideBySide ? 40 : compact ? 27 : 32;
        PreviewTitle.MaxHeight = expanded ? double.PositiveInfinity : sideBySide ? 146 : 82;
        Copy.MaxHeight = expanded ? double.PositiveInfinity : sideBySide ? 160 : 60;
        Copy.MaxWidth = expanded ? 610 : 345;
    }

    internal void UpdateText(ContentEntry item)
    {
        Action.Visibility = item.Label == "" ? Visibility.Collapsed : Visibility.Visible;
        Copy.Visibility = item.Body == "" ? Visibility.Collapsed : Visibility.Visible;
        PriceTag.Visibility = item.Price == "" ? Visibility.Collapsed : Visibility.Visible;
    }
}
