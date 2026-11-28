using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Gui;

public sealed class UrlToImageConverter : IValueConverter
{
    public int DecodeWidth { get; set; } = 256;

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string url || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return null;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.DecodePixelWidth = DecodeWidth;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            return image;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RarityToStarsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var rarity = value is int r ? Math.Clamp(r, 0, 5) : 0;
        return new string('★', rarity) + new string('☆', 5 - rarity);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class VisionToBrushConverter : IValueConverter
{
    private static readonly Dictionary<string, Color> Palette = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pyro"] = Color.FromRgb(0xE2, 0x60, 0x3F),
        ["Hydro"] = Color.FromRgb(0x3F, 0xA6, 0xE2),
        ["Anemo"] = Color.FromRgb(0x5E, 0xD1, 0xB0),
        ["Electro"] = Color.FromRgb(0xA6, 0x6B, 0xE0),
        ["Dendro"] = Color.FromRgb(0x8B, 0xC3, 0x4A),
        ["Cryo"] = Color.FromRgb(0x9F, 0xD9, 0xF0),
        ["Geo"] = Color.FromRgb(0xE0, 0xB2, 0x52)
    };

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var color = value is string vision && Palette.TryGetValue(vision, out var c)
            ? c
            : Color.FromRgb(0x6B, 0x72, 0x80);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class InitialConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is string s && s.Length > 0 ? char.ToUpper(s[0]).ToString() : "?";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var visible = value is not null;
        if (Invert) visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
