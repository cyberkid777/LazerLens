using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Skills;

/// <summary>
/// Этап 2: анализ производительности игрока на конкретном скоре.
/// Возвращает PerformanceVector — насколько хорошо игрок справился.
/// Не знает ничего о карте.
/// </summary>
public static class PerformanceAnalyzer
{
    // UR = 300 давно считается "плохой" игрой, UR = 0 — идеальной. Используется чтобы привести
    // реплей-производные Unstable Rate к той же шкале 0..1, что и остальной PerformanceVector.
    private const double AccuracyNormalizationUr = 300.0;

    public static PerformanceVector Analyze(ExportScore score, ReplayAnalysis? replay = null)
    {
        int totalHits  = score.TotalNotesHit;
        int misses     = score.Statistics.GetValueOrDefault("miss", 0);
        int perfect    = score.Statistics.GetValueOrDefault("perfect", 0);
        int great      = score.Statistics.GetValueOrDefault("great", 0);
        int good       = score.Statistics.GetValueOrDefault("good", 0);
        int ok         = score.Statistics.GetValueOrDefault("ok", 0);
        int meh        = score.Statistics.GetValueOrDefault("meh", 0);
        int ignoreHit  = score.Statistics.GetValueOrDefault("ignore_hit", 0);
        int ignoreMiss = score.Statistics.GetValueOrDefault("ignore_miss", 0);

        double perfectRate = totalHits > 0 ? (double)perfect / totalHits : 0;
        double greatRate   = totalHits > 0 ? (double)great   / totalHits : 0;

        // Combo efficiency
        double comboEff = score.MaxComboPossible is > 0
            ? (double)score.MaxComboHit / score.MaxComboPossible.Value
            : score.Passed ? 1.0 : 0.5;

        // Miss penalty: экспоненциальный штраф
        // 0 miss = 1.0, 1 miss = ~0.97, 5 miss = ~0.86, 20 miss = ~0.55
        double missRate    = totalHits > 0 ? (double)misses / totalHits : 0;
        double missPenalty = Math.Exp(-missRate * 15.0);

        // LN hold quality (только для mania)
        double lnHoldQuality = 1.0;
        int lnTicks = ignoreHit + ignoreMiss;
        if (lnTicks > 0)
            lnHoldQuality = (double)ignoreHit / lnTicks;

        // Overall: взвешенная комбинация
        // accuracy сильно весит, combo важен, miss критичен
        double overall = score.Accuracy * 0.45
                       + comboEff       * 0.30
                       + missPenalty    * 0.25;

        var perf = new PerformanceVector
        {
            AccuracyScore  = score.Accuracy,
            PerfectRate    = perfectRate,
            GreatRate      = greatRate,
            ComboEfficiency = comboEff,
            MissPenalty    = missPenalty,
            LnHoldQuality  = lnHoldQuality,
            Overall        = Math.Clamp(overall, 0.0, 1.0),
        };

        if (replay is { Available: true })
        {
            perf.ReplayUnstableRate      = replay.UnstableRate;
            perf.ReplayAimConsistency    = replay.AimConsistency;
            perf.ColCoordinationScore    = replay.ColCoordinationScore;

            // Реальный тайминг отпускания LN из реплея точнее грубого ignore_hit/ignore_miss соотношения
            if (replay.LnReleaseUnstableRate.HasValue)
                perf.LnHoldQuality = UrToAccuracy(replay.LnReleaseUnstableRate.Value);
        }

        return perf;
    }

    private static double UrToAccuracy(double ur) => Math.Clamp(1.0 - ur / AccuracyNormalizationUr, 0.0, 1.0);

    /// <summary>
    /// Рассчитывает персональный множитель производительности для конкретного скилла.
    /// Разные скиллы по-разному чувствительны к accuracy vs combo vs misses.
    /// </summary>
    public static double GetSkillMultiplier(string skill, PerformanceVector perf)
    {
        // Если есть реплей — предпочитаем реальную точность тайминга/прицела вместо приближения
        // по агрегированной статистике скора (great/perfect rate).
        double? replayAccuracyTerm = perf.ReplayUnstableRate.HasValue
            ? UrToAccuracy(perf.ReplayUnstableRate.Value)
            : perf.ReplayAimConsistency;

        return skill switch
        {
            // Accuracy-чувствительные скиллы — требуют точности в каждой ноте
            "Accuracy" or "Precision" => replayAccuracyTerm.HasValue
                ? replayAccuracyTerm.Value * 0.6 + perf.MissPenalty * 0.2 + perf.AccuracyScore * 0.2
                : perf.AccuracyScore * 0.6 + perf.PerfectRate * 0.3 + perf.MissPenalty * 0.1,

            // LN — учитываем качество удержания отдельно (уточняется реплеем в Analyze)
            "LnControl"
                => perf.AccuracyScore * 0.3 + perf.LnHoldQuality * 0.5 + perf.MissPenalty * 0.2,

            // Combo-критичные скиллы — stamina проверяется отсутствием разрывов
            "Stamina" or "AimStamina" or "TappingStamina"
                => perf.ComboEfficiency * 0.5 + perf.MissPenalty * 0.3 + perf.AccuracyScore * 0.2,

            // Speed и Jack — важны и скорость прохождения и отсутствие miss.
            // Если есть данные координации — учитываем: слабый палец ограничивает Jack/Trill.
            "Speed" or "JackSpeed" or "Stream" =>
                (replayAccuracyTerm ?? perf.AccuracyScore) * 0.4
                + perf.MissPenalty * 0.4
                + perf.ComboEfficiency * 0.2,

            // Chordstream и Trill требуют равномерной работы обеих рук
            "Chordstream" or "TrillCoordination" or "Chordjack" =>
                (perf.ColCoordinationScore.HasValue
                    // с реплеем: coordination весит 30%, остальное — accuracy + miss
                    ? perf.ColCoordinationScore.Value * 0.3
                      + (replayAccuracyTerm ?? perf.AccuracyScore) * 0.4
                      + perf.MissPenalty * 0.3
                    // без реплея: только accuracy + miss
                    : perf.AccuracyScore * 0.5 + perf.MissPenalty * 0.3 + perf.ComboEfficiency * 0.2),

            // Reading — accuracy без combo breaks важнее
            "DensityReading" or "SvReading"
                => perf.AccuracyScore * 0.5 + perf.ComboEfficiency * 0.4 + perf.MissPenalty * 0.1,

            // По умолчанию — overall
            _ => perf.Overall
        };
    }
}
