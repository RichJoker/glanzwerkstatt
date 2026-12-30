using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace Glanzwerkstatt.Manager;

public enum Area { Pages, Prices, Gallery, Banners, Popups }

public sealed class ContentEntry : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T current, T value, [CallerMemberName] string property = "")
    {
        if (Equals(current, value)) return;
        current = value;
        PropertyChanged?.Invoke(this, new(property));
        if (property == nameof(Title)) PropertyChanged?.Invoke(this, new(nameof(ListTitle)));
    }

    public string Key { get; set; } = "";
    public string Title { get; set => Set(ref field, value); } = "";
    public string Group { get; set => Set(ref field, value); } = "";
    public string Body { get; set => Set(ref field, value); } = "";
    public string Price { get; set => Set(ref field, value); } = "";
    public string Label { get; set => Set(ref field, value); } = "";
    public string Link { get; set => Set(ref field, value); } = "";
    public string Alt { get; set => Set(ref field, value); } = "";
    public string Image { get; set => Set(ref field, value); } = "";
    public string Source { get; set => Set(ref field, value); } = "";
    public bool IsVideo { get; set => Set(ref field, value); }
    public bool Enabled { get; set => Set(ref field, value); } = true;
    public int Palette { get; set => Set(ref field, value); }
    public int Frequency { get; set => Set(ref field, value); }
    public DateTime? Start { get; set => Set(ref field, value); }
    public DateTime? End { get; set => Set(ref field, value); }

    [JsonIgnore] public string ListTitle => string.IsNullOrWhiteSpace(Title)
        ? "Ohne Titel" : Title.ReplaceLineEndings(" ");
    [JsonIgnore] public BitmapSource? Thumbnail { get; set => Set(ref field, value); }
}
