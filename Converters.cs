using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SkillFinder;

/// <summary>#RRGGBB 字符串 → Brush，用于按条目配色。</summary>
public sealed class HexBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        try
        {
            var c = (Color)ColorConverter.ConvertFromString(value as string ?? "#7C5CFF");
            return new SolidColorBrush(c);
        }
        catch { return new SolidColorBrush(Color.FromRgb(0x7C, 0x5C, 0xFF)); }
    }

    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>false → Visible，true → Collapsed（用于 Logo 占位块）。</summary>
public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true
           ? System.Windows.Visibility.Collapsed
           : System.Windows.Visibility.Visible;

    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>字符串是否为空 → Visibility（空则折叠）。</summary>
public sealed class EmptyToCollapsedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => string.IsNullOrWhiteSpace(value as string)
           ? System.Windows.Visibility.Collapsed
           : System.Windows.Visibility.Visible;

    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
