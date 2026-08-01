using System.Globalization;
using Avalonia.Data.Converters;

namespace OsuMetric.Desktop.Converters;

/// <summary>PP иногда null (карта не найдена локально при экспорте) — показываем прочерк вместо "pp" без числа.</summary>
public class PPTextConverter : IValueConverter
{
    public static readonly PPTextConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is double pp ? $"{pp:0}pp" : "—";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
