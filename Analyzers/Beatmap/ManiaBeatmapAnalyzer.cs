using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mania.Objects;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Beatmap;

/// <summary>
/// Этап 1 для mania: анализирует содержимое карты и возвращает MapSkillVector.
/// Не знает ничего об игроке — только что требует карта.
/// </summary>
public static class ManiaBeatmapAnalyzer
{
    // Временное окно для аккордов (мс) — ноты внутри считаются одновременными
    private const double ChordWindow = 16.0;

    // Jack: повторение одной колонки быстрее этого порога (мс между нотами)
    // 150мс = 200 BPM single tap
    private const double JackThresholdMs = 150.0;

    // Trill: чередование двух колонок быстрее этого порога
    private const double TrillThresholdMs = 200.0;

    // Chordjack/chordstream: соседние аккорды быстрее этого порога считаются связанными
    // (иначе это просто два отдельных редких аккорда, а не паттерн)
    private const double ChordJackThresholdMs = 180.0;

    // Доля общих колонок между соседними аккордами, начиная с которой это
    // считается повторением (jack), а не переходом (stream)
    private const double ChordRepeatSimilarity = 0.5;

    public static MapSkillVector Analyze(IBeatmap beatmap, int keyCount)
    {
        var allNotes = beatmap.HitObjects
            .OfType<ManiaHitObject>()
            .OrderBy(h => h.StartTime)
            .ToList();

        var holdNotes = beatmap.HitObjects
            .OfType<HoldNote>()
            .ToList();

        if (allNotes.Count == 0)
            return new MapSkillVector { DataSource = "BeatmapFile" };

        double mapLength = allNotes[^1].StartTime - allNotes[0].StartTime;
        if (mapLength <= 0) mapLength = 1;

        // ── Группировка в тики (временные слоты) ────────────────────────────
        var ticks = GroupIntoTicks(allNotes, ChordWindow);

        // ── Базовые соотношения ──────────────────────────────────────────────
        // LN ratio: доля нот которые являются LN (hold notes)
        double lnRatio = allNotes.Count > 0
            ? (double)holdNotes.Count / allNotes.Count
            : 0;

        // ── NPS (notes per second) ───────────────────────────────────────────
        double mapLengthSec = mapLength / 1000.0;
        double avgNps = allNotes.Count / mapLengthSec;

        // Peak NPS: максимум в скользящем окне 500мс
        double peakNps = CalcPeakNps(allNotes, windowMs: 500);

        // ── Анализ по колонкам ───────────────────────────────────────────────
        var perColumn = Enumerable.Range(0, keyCount)
            .Select(c => allNotes.Where(n => n.Column == c).OrderBy(n => n.StartTime).ToList())
            .ToList();

        // ── Jack analysis (single column) — Minijack/Longjack на референсе ──
        double jackSpeedScore = CalcJackSpeed(perColumn);

        // ── Stream analysis ──────────────────────────────────────────────────
        // Stream = быстрые одиночные ноты, каждая в разной колонке
        // Фильтруем тики с одной нотой и меряем их плотность
        var singleTicks = ticks.Where(t => t.Notes.Count == 1).Select(t => t.Time).ToList();
        double streamBpm = CalcPeakBpm(singleTicks, windowNotes: 16);
        double streamScore = Math.Min(1.0, streamBpm / 280.0);

        // ── Chordstream vs Chordjack ─────────────────────────────────────────
        // Оба — быстрые аккорды (2+ ноты одновременно), но отличаются тем, ЧТО
        // происходит между соседними аккордами: чордстрим "едет" по клавиатуре
        // (колонки меняются — jumpstream/handstream на референсе), а чорджек
        // повторяет те же колонки (chordjack). Раньше это не различалось —
        // джек-карты с тяжёлыми аккордами ошибочно получали высокий Chordstream
        // вместо Chordjack.
        var chordTicks = ticks.Where(t => t.Notes.Count >= 2).ToList();
        var (chordstreamScore, chordjackScore) = CalcChordPatternScores(chordTicks);

        // ── Trill analysis ───────────────────────────────────────────────────
        double trillScore = CalcTrillScore(perColumn, keyCount);

        // ── SV analysis ──────────────────────────────────────────────────────
        double svScore = CalcSvComplexity(beatmap, mapLength);

        // ── Technical: ритмическая нерегулярность ───────────────────────────
        // Высокая дисперсия snap-значений = паттерн технический
        // Считаем через snap deviation от основного BPM
        double techScore = CalcTechnicalScore(ticks, beatmap);

        // ── Stamina ──────────────────────────────────────────────────────────
        // Длина карты × плотность нот в пике
        double densityScore = Math.Min(1.0, peakNps / 25.0);
        // Stamina растёт с длиной: 60 сек = 0.33, 120 сек = 0.67, 180+ сек = 1.0
        double lengthFactor = Math.Min(1.0, mapLengthSec / 180.0);
        double staminaScore = densityScore * (0.4 + 0.6 * lengthFactor);

        // ── LN Control ───────────────────────────────────────────────────────
        // Насколько карта требует хорошего LN control
        // LN ratio + есть ли длинные LN (требуют удержания)
        double avgHoldLength = holdNotes.Count > 0
            ? holdNotes.Average(h => h.Duration)
            : 0;
        // Длинные LN (>500мс) сильнее требуют control
        double longLnFactor = Math.Min(1.0, avgHoldLength / 500.0);
        double lnControlScore = lnRatio * (0.4 + 0.6 * longLnFactor);

        return new MapSkillVector
        {
            Stream            = Clamp(streamScore),
            Chordstream       = Clamp(chordstreamScore),
            JackSpeed         = Clamp(jackSpeedScore),
            Chordjack         = Clamp(chordjackScore),
            Stamina           = Clamp(staminaScore),
            Density           = Clamp(densityScore),
            LnControl         = Clamp(lnControlScore),
            Technical         = Clamp(techScore),
            TrillCoordination = Clamp(trillScore),
            SvReading         = Clamp(svScore),
            DataSource        = "BeatmapFile",
        };
    }

    // ── Вспомогательные структуры ────────────────────────────────────────────

    private record Tick(double Time, List<ManiaHitObject> Notes);

    // ── Вспомогательные методы ───────────────────────────────────────────────

    private static List<Tick> GroupIntoTicks(List<ManiaHitObject> notes, double window)
    {
        var result = new List<Tick>();
        if (notes.Count == 0) return result;

        var current = new List<ManiaHitObject> { notes[0] };
        double startTime = notes[0].StartTime;

        for (int i = 1; i < notes.Count; i++)
        {
            if (notes[i].StartTime - startTime <= window)
            {
                current.Add(notes[i]);
            }
            else
            {
                result.Add(new Tick(startTime, current));
                current = new List<ManiaHitObject> { notes[i] };
                startTime = notes[i].StartTime;
            }
        }

        result.Add(new Tick(startTime, current));
        return result;
    }

    /// <summary>
    /// Считает peak BPM в скользящем окне из N нот.
    /// Более надёжно чем окно по времени для нерегулярных паттернов.
    /// </summary>
    private static double CalcPeakBpm(List<double> times, int windowNotes)
    {
        if (times.Count < windowNotes) return 0;

        double minSpan = double.MaxValue;

        for (int i = windowNotes - 1; i < times.Count; i++)
        {
            double span = times[i] - times[i - windowNotes + 1];
            if (span > 0 && span < minSpan)
                minSpan = span;
        }

        if (minSpan == double.MaxValue || minSpan <= 0) return 0;

        // BPM = количество интервалов / время в минутах
        return (windowNotes - 1) / (minSpan / 60000.0);
    }

    private static double CalcPeakNps(List<ManiaHitObject> notes, double windowMs)
    {
        double peak = 0;
        int left = 0;

        for (int right = 0; right < notes.Count; right++)
        {
            while (notes[right].StartTime - notes[left].StartTime > windowMs)
                left++;

            double nps = (right - left + 1) / (windowMs / 1000.0);
            if (nps > peak) peak = nps;
        }

        return peak;
    }

    /// <summary>
    /// Jack (одна колонка) = 3+ нот подряд в одной колонке с интервалом меньше JackThresholdMs.
    /// Соответствует Minijack/Longjack на референсе паттернов.
    /// </summary>
    private static double CalcJackSpeed(List<List<ManiaHitObject>> perColumn)
    {
        double maxJackBpm = 0;

        foreach (var col in perColumn)
        {
            if (col.Count < 2) continue;

            int runLength = 1;
            for (int i = 1; i < col.Count; i++)
            {
                double dt = col[i].StartTime - col[i - 1].StartTime;

                if (dt <= JackThresholdMs)
                {
                    runLength++;

                    if (runLength >= 3)
                    {
                        double bpm = 60000.0 / dt;
                        if (bpm > maxJackBpm) maxJackBpm = bpm;
                    }
                }
                else
                {
                    runLength = 1;
                }
            }
        }

        return Math.Min(1.0, maxJackBpm / 300.0);
    }

    /// <summary>
    /// Разделяет переходы между соседними аккордами (2+ ноты одновременно) на два типа:
    /// Chordjack — колонки повторяются (тот же чорд жакается), Chordstream — колонки
    /// меняются (аккорд "едет" по клавиатуре, как jumpstream/handstream на референсе).
    /// До этого оба паттерна мерялись одной формулой, из-за чего повторяющиеся
    /// чорды (настоящий chordjack) ошибочно давали высокий Chordstream.
    /// </summary>
    private static (double Chordstream, double Chordjack) CalcChordPatternScores(List<Tick> chordTicks)
    {
        if (chordTicks.Count < 2)
            return (0, 0);

        int jackCount = 0, streamCount = 0;
        double maxJackBpm = 0, maxStreamBpm = 0;

        for (int i = 1; i < chordTicks.Count; i++)
        {
            double dt = chordTicks[i].Time - chordTicks[i - 1].Time;
            if (dt <= 0 || dt > ChordJackThresholdMs)
                continue;

            var prevCols = chordTicks[i - 1].Notes.Select(n => n.Column).ToHashSet();
            var curCols = chordTicks[i].Notes.Select(n => n.Column).ToHashSet();

            int overlap = prevCols.Intersect(curCols).Count();
            int union = prevCols.Union(curCols).Count();
            double similarity = union > 0 ? (double)overlap / union : 0;
            double bpm = 60000.0 / dt;

            if (similarity >= ChordRepeatSimilarity)
            {
                jackCount++;
                if (bpm > maxJackBpm) maxJackBpm = bpm;
            }
            else
            {
                streamCount++;
                if (bpm > maxStreamBpm) maxStreamBpm = bpm;
            }
        }

        double totalTransitions = chordTicks.Count - 1;

        double jackDensity = totalTransitions > 0 ? jackCount / totalTransitions : 0;
        double chordjackScore = Math.Min(1.0, maxJackBpm / 220.0) * Math.Min(1.0, jackDensity * 2.0);

        double streamDensity = totalTransitions > 0 ? streamCount / totalTransitions : 0;
        double chordstreamScore = Math.Min(1.0, maxStreamBpm / 250.0) * Math.Min(1.0, streamDensity * 2.0);

        return (Clamp(chordstreamScore), Clamp(chordjackScore));
    }

    /// <summary>
    /// Трель: чередование двух соседних колонок с коротким интервалом.
    /// A-B-A-B-A-B где каждый переход < TrillThresholdMs.
    /// </summary>
    private static double CalcTrillScore(List<List<ManiaHitObject>> perColumn, int keyCount)
    {
        double maxTrillScore = 0;

        for (int c1 = 0; c1 < keyCount - 1; c1++)
        {
            int c2 = c1 + 1;
            if (perColumn[c1].Count < 3 || perColumn[c2].Count < 3) continue;

            // Мёрджим две колонки, сортируем по времени
            var merged = perColumn[c1]
                .Select(n => (n.StartTime, Col: c1))
                .Concat(perColumn[c2].Select(n => (n.StartTime, Col: c2)))
                .OrderBy(x => x.StartTime)
                .ToList();

            int trillCount = 0;
            int candidateCount = Math.Max(1, merged.Count - 2);

            for (int i = 2; i < merged.Count; i++)
            {
                var (t0, col0) = merged[i - 2];
                var (t1, col1) = merged[i - 1];
                var (t2, col2) = merged[i];

                // Чередование колонок
                bool isAlternating = col0 != col1 && col1 != col2 && col0 == col2;
                // Оба перехода быстрые
                bool isFast = (t2 - t0) <= TrillThresholdMs * 2;

                if (isAlternating && isFast)
                    trillCount++;
            }

            double trillFraction = (double)trillCount / candidateCount;
            // Нормализуем: если >30% переходов это трель → высокий скор
            double score = Math.Min(1.0, trillFraction / 0.3);

            if (score > maxTrillScore)
                maxTrillScore = score;
        }

        return maxTrillScore;
    }

    /// <summary>
    /// SV сложность: частота и амплитуда изменений скорости скролла.
    /// </summary>
    private static double CalcSvComplexity(IBeatmap beatmap, double mapLength)
    {
        var svChanges = beatmap.ControlPointInfo.EffectPoints
            .Where(p => p.ScrollSpeed != 1.0)
            .OrderBy(p => p.Time)
            .ToList();

        if (svChanges.Count == 0) return 0;

        // Плотность изменений (на минуту карты)
        double mapMinutes = mapLength / 60000.0;
        double changeRate = svChanges.Count / Math.Max(0.1, mapMinutes);
        double densityScore = Math.Min(1.0, changeRate / 30.0); // 30 изменений/мин = максимум

        // Амплитуда: разброс значений SV
        double minSv = svChanges.Min(p => p.ScrollSpeed);
        double maxSv = svChanges.Max(p => p.ScrollSpeed);
        double amplitude = Math.Min(1.0, (maxSv - minSv) / 2.0); // диапазон 2x = максимум

        // Резкие изменения (соседние SV сильно отличаются) = трудно читать
        double sharpChanges = 0;
        for (int i = 1; i < svChanges.Count; i++)
        {
            double ratio = Math.Abs(svChanges[i].ScrollSpeed - svChanges[i-1].ScrollSpeed);
            sharpChanges += Math.Min(1.0, ratio / 1.5);
        }
        double sharpScore = svChanges.Count > 1
            ? Math.Min(1.0, sharpChanges / (svChanges.Count - 1))
            : 0;

        return densityScore * 0.4 + amplitude * 0.3 + sharpScore * 0.3;
    }

    /// <summary>
    /// Техничность: два компонента.
    /// 1. Snap diversity: сколько разных snap значений используется (1/4, 1/6, 1/8...)
    /// 2. Ритмическая нерегулярность: доля нот с нестандартным snap
    /// </summary>
    private static double CalcTechnicalScore(List<Tick> ticks, IBeatmap beatmap)
    {
        if (ticks.Count < 4) return 0;

        var timingPoints = beatmap.ControlPointInfo.TimingPoints
            .OrderBy(p => p.Time)
            .ToList();

        if (timingPoints.Count == 0) return 0;

        // Стандартные snap значения в долях beat (1/4 = 16th, 1/3 = 12th и т.д.)
        // Чем больше разных снэпов — тем техничнее
        var snapBuckets = new HashSet<string>();
        int irregularCount = 0;
        int checkedCount = 0;

        // Tolerance: насколько близко к snap чтобы считать его "стандартным"
        const double tolerance = 0.08;

        // Все поддерживаемые snap'ы: 1/1, 1/2, 1/3, 1/4, 1/6, 1/8, 1/12, 1/16
        var knownSnaps = new (double value, string name)[]
        {
            (1.0/1,  "1/1"),
            (1.0/2,  "1/2"),
            (3.0/4,  "3/4"),
            (1.0/3,  "1/3"),
            (1.0/4,  "1/4"),
            (1.0/6,  "1/6"),
            (1.0/8,  "1/8"),
            (1.0/12, "1/12"),
            (1.0/16, "1/16"),
        };

        for (int i = 1; i < ticks.Count; i++)
        {
            double dt = ticks[i].Time - ticks[i - 1].Time;
            if (dt <= 0 || dt > 2000) continue;

            var tp = timingPoints.LastOrDefault(p => p.Time <= ticks[i].Time)
                  ?? timingPoints[0];

            double beatLength = tp.BeatLength;
            if (beatLength <= 0) continue;

            double normalizedDt = dt / beatLength;

            string? matchedSnap = null;
            double minDev = double.MaxValue;

            foreach (var (snapValue, snapName) in knownSnaps)
            {
                double dev = Math.Abs(normalizedDt - snapValue);
                if (dev < minDev)
                {
                    minDev = dev;
                    matchedSnap = snapName;
                }
            }

            if (minDev <= tolerance && matchedSnap != null)
                snapBuckets.Add(matchedSnap);
            else
                irregularCount++;

            checkedCount++;
        }

        if (checkedCount == 0) return 0;

        // Snap diversity: 1 snap (только 1/4) = 0.0, 4+ разных snap = 1.0
        double diversityScore = Math.Min(1.0, (snapBuckets.Count - 1) / 4.0);

        // Irregular fraction: доля нот с нестандартным ритмом
        double irregularScore = Math.Min(1.0, (double)irregularCount / checkedCount * 3.0);

        // Итог: diversity весит больше чем irregularity
        return diversityScore * 0.7 + irregularScore * 0.3;
    }

    private static double Clamp(double v) => Math.Clamp(v, 0.0, 1.0);
}
