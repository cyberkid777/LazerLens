using System.Globalization;
using Avalonia.Data.Converters;
using FluentIcons.Common;

namespace OsuMetric.Desktop.Converters;

/// <summary>
/// NavigationItem.Symbol в OsuMetric.Core — обычная строка (Core не знает про FluentIcons,
/// платформенно-независим). Этот конвертер превращает её в реальный enum для SymbolIcon.
/// </summary>
public class SymbolNameConverter : IValueConverter
{
    public static readonly SymbolNameConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string name && Enum.TryParse<Symbol>(name, out var symbol))
            return symbol;

        return Symbol.Question;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
