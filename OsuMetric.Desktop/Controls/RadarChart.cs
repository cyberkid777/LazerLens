using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace OsuMetric.Desktop.Controls;

/// <summary>
/// Radar/spider-chart, рисуется напрямую через Render() — без стороннего чарт-движка.
/// (LiveCharts2 PolarChart вызывал зависание Dashboard при повторном открытии страницы —
/// см. Docs/project memory; вместо борьбы с чужой библиотекой рисуем сами, это тривиально.)
/// </summary>
public class RadarChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<double>?> ValuesProperty =
        AvaloniaProperty.Register<RadarChart, IReadOnlyList<double>?>(nameof(Values));

    public static readonly StyledProperty<IReadOnlyList<string>?> LabelsProperty =
        AvaloniaProperty.Register<RadarChart, IReadOnlyList<string>?>(nameof(Labels));

    public IReadOnlyList<double>? Values
    {
        get => GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public IReadOnlyList<string>? Labels
    {
        get => GetValue(LabelsProperty);
        set => SetValue(LabelsProperty, value);
    }

    private static readonly IBrush GridBrush = new SolidColorBrush(Color.Parse("#33FFFFFF"));
    private static readonly IBrush SpokeBrush = new SolidColorBrush(Color.Parse("#22FFFFFF"));
    private static readonly IBrush FillBrush = new SolidColorBrush(Color.Parse("#66FF66AA"));
    private static readonly IBrush StrokeBrush = new SolidColorBrush(Color.Parse("#FF66AA"));
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.Parse("#C9CDD3"));

    static RadarChart()
    {
        AffectsRender<RadarChart>(ValuesProperty, LabelsProperty, BoundsProperty);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var values = Values;
        var labels = Labels;

        if (values == null || labels == null || values.Count == 0 || values.Count != labels.Count)
            return;

        int n = values.Count;
        double w = Bounds.Width;
        double h = Bounds.Height;

        if (w <= 0 || h <= 0)
            return;

        const double labelPadding = 46;
        double radius = Math.Max(10, Math.Min(w, h) / 2 - labelPadding);
        var center = new Point(w / 2, h / 2);

        Point PointFor(int i, double value)
        {
            double angle = -Math.PI / 2 + i * (2 * Math.PI / n);
            double r = radius * Math.Clamp(value, 0, 1);
            return new Point(center.X + r * Math.Cos(angle), center.Y + r * Math.Sin(angle));
        }

        var gridPen = new Pen(GridBrush, 1);
        var spokePen = new Pen(SpokeBrush, 1);
        var strokePen = new Pen(StrokeBrush, 2);

        // Сетка: концентрические кольца на 25/50/75/100%
        for (int ring = 1; ring <= 4; ring++)
        {
            double frac = ring / 4.0;
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                for (int i = 0; i < n; i++)
                {
                    var p = PointFor(i, frac);
                    if (i == 0) ctx.BeginFigure(p, false);
                    else ctx.LineTo(p);
                }
                ctx.EndFigure(true);
            }
            context.DrawGeometry(null, gridPen, geo);
        }

        // Спицы + подписи
        for (int i = 0; i < n; i++)
        {
            context.DrawLine(spokePen, center, PointFor(i, 1.0));

            double angle = -Math.PI / 2 + i * (2 * Math.PI / n);
            var labelPos = new Point(center.X + (radius + 22) * Math.Cos(angle), center.Y + (radius + 22) * Math.Sin(angle));

            var formatted = new FormattedText(
                labels[i],
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                11,
                LabelBrush);

            context.DrawText(formatted, new Point(labelPos.X - formatted.Width / 2, labelPos.Y - formatted.Height / 2));
        }

        // Полигон значений
        var dataGeo = new StreamGeometry();
        using (var ctx = dataGeo.Open())
        {
            for (int i = 0; i < n; i++)
            {
                var p = PointFor(i, values[i]);
                if (i == 0) ctx.BeginFigure(p, true);
                else ctx.LineTo(p);
            }
            ctx.EndFigure(true);
        }
        context.DrawGeometry(FillBrush, strokePen, dataGeo);
    }
}
