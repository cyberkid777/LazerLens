using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Scoring;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Строит ReplayAnalysis для mania из результата headless-симуляции: UR, ранний/поздний bias,
/// точность отпускания LN и точность по колонкам. Использует официальные формулы лазера
/// (HitEventExtensions.CalculateUnstableRate/CalculateAverageHitError), а не свою статистику.
/// </summary>
public static class ManiaReplayAnalyzer
{
    // UR = 300 давно считается "плохой" игрой на клавиатуре, UR = 0 — идеальной.
    private const double AccuracyNormalizationUr = 300.0;

    public static ReplayAnalysis Analyze(SimulationResult sim)
    {
        var tapEvents = new List<HitEvent>();
        var releaseEvents = new List<HitEvent>();
        var perColumnEvents = new Dictionary<int, List<HitEvent>>();

        foreach (var hitEvent in sim.HitEvents)
        {
            if (hitEvent.HitObject is not ManiaHitObject maniaObject)
                continue;

            // HoldNoteBody — тики удержания (ignore_hit/ignore_miss в статистике), у них нет
            // чёткого "момента" удара — не несут таймингового сигнала, пропускаем.
            if (maniaObject is HoldNoteBody)
                continue;

            if (maniaObject is TailNote)
                releaseEvents.Add(hitEvent);
            else
                tapEvents.Add(hitEvent);

            if (!perColumnEvents.TryGetValue(maniaObject.Column, out var columnEvents))
                perColumnEvents[maniaObject.Column] = columnEvents = new List<HitEvent>();
            columnEvents.Add(hitEvent);
        }

        var perColumnAccuracy = perColumnEvents.ToDictionary(
            kv => kv.Key,
            kv => UrToAccuracy(kv.Value.CalculateUnstableRate()?.Result));

        double? colCoordination = CalcColCoordinationScore(perColumnAccuracy);

        return new ReplayAnalysis
        {
            Available = true,
            DataSource = "Simulated",
            UnstableRate = tapEvents.CalculateUnstableRate()?.Result,
            MeanHitOffsetMs = tapEvents.CalculateAverageHitError(),
            LnReleaseUnstableRate = releaseEvents.CalculateUnstableRate()?.Result,
            LnReleaseMeanOffsetMs = releaseEvents.CalculateAverageHitError(),
            PerColumnAccuracy = perColumnAccuracy,
            ColCoordinationScore = colCoordination,
        };
    }

    private static double UrToAccuracy(double? ur) =>
        ur == null ? 1.0 : Math.Clamp(1.0 - ur.Value / AccuracyNormalizationUr, 0.0, 1.0);

    /// <summary>
    /// Координация между пальцами: 1.0 = все колонки одинаково точны,
    /// 0.0 = один палец совсем неточный при идеальных других.
    /// max_possible_stddev = 0.5 (когда половина колонок accuracy=1.0, другая = 0.0)
    /// </summary>
    private static double? CalcColCoordinationScore(Dictionary<int, double> perColumnAccuracy)
    {
        if (perColumnAccuracy.Count < 2)
            return null;

        var values = perColumnAccuracy.Values.ToList();
        double mean = values.Average();
        double variance = values.Sum(v => (v - mean) * (v - mean)) / values.Count;
        double stddev = Math.Sqrt(variance);

        // max_possible_stddev для значений в [0..1] = 0.5
        const double maxStddev = 0.5;
        return Math.Clamp(1.0 - stddev / maxStddev, 0.0, 1.0);
    }
}
