using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace OsuMetric.Desktop.Converters;

/// <summary>Красит rank-бейдж по буквенной оценке: X/SS золото, S жёлтый, A зелёный, B синий, C фиолетовый, D/F красный.</summary>
public class RankToBrushConverter : IValueConverter
{
    public static readonly RankToBrushConverter Instance = new();

    private static readonly IBrush Gold = new SolidColorBrush(Color.Parse("#FFD700"));
    private static readonly IBrush Yellow = new SolidColorBrush(Color.Parse("#FFC857"));
    private static readonly IBrush Green = new SolidColorBrush(Color.Parse("#5DD39E"));
    private static readonly IBrush Blue = new SolidColorBrush(Color.Parse("#4FC3F7"));
    private static readonly IBrush Purple = new SolidColorBrush(Color.Parse("#B39DDB"));
    private static readonly IBrush Red = new SolidColorBrush(Color.Parse("#FF5D73"));
    private static readonly IBrush Gray = new SolidColorBrush(Color.Parse("#9198A4"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string rank = value as string ?? "";

        return rank.ToUpperInvariant() switch
        {
            "X" or "XH" or "SS" or "SSH" => Gold,
            "S" or "SH" => Yellow,
            "A" => Green,
            "B" => Blue,
            "C" => Purple,
            "D" => Red,
            _ => Gray
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
