using System.Globalization;
using Avalonia.Data.Converters;

namespace OsuMetric.Desktop.Converters;

/// <summary>Ширина сайдбара: 240px развёрнут, 70px свёрнут (см. Spacing.axaml / UI_SPEC.md).</summary>
public class BoolToSidebarWidthConverter : IValueConverter
{
    public static readonly BoolToSidebarWidthConverter Instance = new();

    private const double ExpandedWidth = 240;
    private const double CollapsedWidth = 70;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? ExpandedWidth : CollapsedWidth;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
