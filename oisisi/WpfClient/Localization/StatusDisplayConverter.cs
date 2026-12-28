using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WpfClient.Localization;

// The underlying enum/string remains R/V. Both translated labels are binding inputs,
// so cells update immediately on language change without resetting selection or filtering.
public sealed class StatusDisplayConverter : IMultiValueConverter
{
    public static StatusDisplayConverter Instance { get; } = new();

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length != 3) return string.Empty;
        return values[0]?.ToString() switch
        {
            "R" => values[1] as string ?? "R",
            "V" => values[2] as string ?? "V",
            _ => string.Empty
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => targetTypes.Select(_ => DependencyProperty.UnsetValue).ToArray();
}
