using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using OneClick.Services;

namespace OneClick.Infrastructure;

/// <summary>Converts a "#RRGGBB" string into a frozen brush for theme swatches.</summary>
public sealed class HexToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string hex) return Brushes.Transparent;
        var brush = new SolidColorBrush(ThemeService.Parse(hex));
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
