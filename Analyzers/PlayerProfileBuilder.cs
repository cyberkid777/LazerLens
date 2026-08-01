using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers;

/// <summary>
/// Агрегирует ScoreSkillContribution всех скоров в PlayerProfile.
///
/// Ключевые идеи:
/// - Mania и osu!std считаются полностью раздельно
/// - Temporal decay: скоры давностью полгода весят в ~2 раза меньше свежих
/// - Confidence: растёт с количеством скоров на картах где этот скилл важен
/// - Временные периоды: 7d, 30d, year, alltime считаются независимо
/// </summary>
public static class PlayerProfileBuilder
{
    // Период полураспада для temporal decay (в днях).
    // 180 дней → скор полугодовой давности весит в 2 раза меньше свежего.
    private const double HalfLifeDays = 180.0;

    // Минимальный mapSkill чтобы скор учитывался в этом скилле
    private const double MinMapSkillThreshold = 0.1;

    // Сколько скоров нужно для confidence = 1.0
    private const double FullConfidenceScores = 50.0;

    // Рулсеты которые мы поддерживаем (остальные игнорируются)
    private static readonly HashSet<string> SupportedRulesets = ["mania", "osu"];

    public static PlayerProfile Build(List<ScoreSkillContribution> contributions)
    {
        var now = DateTimeOffset.UtcNow;

        // Считаем количество скоров по рулсетам
        var byRuleset = contributions
            .GroupBy(s => s.Ruleset)
            .ToDictionary(g => g.Key, g => g.Count());

        var profile = new PlayerProfile
        {
            GeneratedAt    = now,
            TotalScores    = contributions.Count,
            PrimaryRuleset = GetPrimaryRuleset(contributions),
            ScoresByRuleset = byRuleset,
        };

        // ── mania ────────────────────────────────────────────────────────────
        var maniaScores = contributions
            .Where(s => s.Ruleset == "mania")
            .ToList();

        profile.Mania = new RulesetProfile
        {
            AllTime    = BuildWindow(maniaScores, now, daysBack: null),
            LastYear   = BuildWindow(maniaScores, now, daysBack: 365),
            Last30Days = BuildWindow(maniaScores, now, daysBack: 30),
            Last7Days  = BuildWindow(maniaScores, now, daysBack: 7),
            Timeline   = BuildTimeline(maniaScores),
        };

        // ── osu!std ──────────────────────────────────────────────────────────
        var osuScores = contributions
            .Where(s => s.Ruleset == "osu")
            .ToList();

        profile.Osu = new RulesetProfile
        {
            AllTime    = BuildWindow(osuScores, now, daysBack: null),
            LastYear   = BuildWindow(osuScores, now, daysBack: 365),
            Last30Days = BuildWindow(osuScores, now, daysBack: 30),
            Last7Days  = BuildWindow(osuScores, now, daysBack: 7),
            Timeline   = BuildTimeline(osuScores),
        };

        return profile;
    }

    private static SkillWindow BuildWindow(
        List<ScoreSkillContribution> all,
        DateTimeOffset now,
        int? daysBack)
    {
        var scores = daysBack.HasValue
            ? all.Where(s => (now - s.Date).TotalDays <= daysBack.Value).ToList()
            : all;

        var window = new SkillWindow { ScoreCount = scores.Count };

        if (scores.Count == 0)
            return window;

        // Все скиллы которые встречаются в скорах этого рулсета
        var allSkills = scores
            .SelectMany(s => s.SkillContributions.Keys)
            .Distinct()
            .ToList();

        foreach (var skill in allSkills)
        {
            double weightedSum   = 0;
            double totalWeight   = 0;
            double confidenceSum = 0;

            foreach (var score in scores)
            {
                if (!score.SkillContributions.TryGetValue(skill, out double skillValue))
                    continue;

                double mapSkillValue = GetMapSkillValue(score.MapSkills, skill);

                // Карта почти не требует этот скилл — не учитываем
                if (mapSkillValue < MinMapSkillThreshold)
                    continue;

                // Temporal weight: e^(-ln(2) * days / halfLife)
                double ageDays    = (now - score.Date).TotalDays;
                double timeWeight = Math.Exp(-Math.Log(2) * ageDays / HalfLifeDays);

                // Итоговый вес: время × важность скилла на карте
                double scoreWeight = timeWeight * mapSkillValue;

                weightedSum  += skillValue * scoreWeight;
                totalWeight  += scoreWeight;

                // Confidence: каждый скор где карта реально требует скилл
                if (mapSkillValue > 0.3)
                    confidenceSum += mapSkillValue;
            }

            if (totalWeight > 0)
            {
                window.Skills[skill]     = Math.Clamp(weightedSum / totalWeight, 0.0, 1.0);
                window.Confidence[skill] = Math.Min(1.0, confidenceSum / FullConfidenceScores);
            }
        }

        if (window.Skills.Count == 0)
            return window;

        FillLevels(window);

        // Агрегируем паттерны миссов если есть данные реплеев
        var missPatterns = BuildMissPatterns(scores);
        if (missPatterns != null)
            window.MissPatterns = missPatterns;

        return window;
    }

    /// <summary>
    /// Строит помесячную динамику скиллов: по одному снимку на каждый календарный месяц,
    /// в котором были скоры. В отличие от BuildWindow — без temporal decay (это конкретный
    /// месяц, а не "текущее" состояние), взвешиваем только важностью скилла на карте.
    /// </summary>
    private static List<TimelineEntry> BuildTimeline(List<ScoreSkillContribution> scores)
    {
        if (scores.Count == 0)
            return new();

        return scores
            .GroupBy(s => new DateTime(s.Date.Year, s.Date.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => BuildTimelineEntry(g.Key, g.ToList()))
            .ToList();
    }

    private static TimelineEntry BuildTimelineEntry(DateTime month, List<ScoreSkillContribution> monthScores)
    {
        var entry = new TimelineEntry
        {
            Month      = month.ToString("yyyy-MM"),
            ScoreCount = monthScores.Count,
        };

        var allSkills = monthScores
            .SelectMany(s => s.SkillContributions.Keys)
            .Distinct()
            .ToList();

        foreach (var skill in allSkills)
        {
            double weightedSum = 0;
            double totalWeight = 0;

            foreach (var score in monthScores)
            {
                if (!score.SkillContributions.TryGetValue(skill, out double skillValue))
                    continue;

                double mapSkillValue = GetMapSkillValue(score.MapSkills, skill);
                if (mapSkillValue < MinMapSkillThreshold)
                    continue;

                weightedSum += skillValue * mapSkillValue;
                totalWeight += mapSkillValue;
            }

            if (totalWeight > 0)
                entry.Skills[skill] = Math.Clamp(weightedSum / totalWeight, 0.0, 1.0);
        }

        entry.PrimarySkill = entry.Skills.Count > 0
            ? entry.Skills.MaxBy(kv => kv.Value).Key
            : null;

        return entry;
    }

    private static MissPatternProfile? BuildMissPatterns(List<ScoreSkillContribution> scores)
    {
        var scoresWithReplay = scores
            .Where(s => s.MissesByPattern != null)
            .ToList();

        if (scoresWithReplay.Count == 0)
            return null;

        var totals = new Dictionary<string, int>();
        int totalMisses = 0;

        foreach (var score in scoresWithReplay)
        {
            foreach (var (pattern, count) in score.MissesByPattern!)
            {
                totals[pattern] = totals.GetValueOrDefault(pattern) + count;
                totalMisses += count;
            }
        }

        var missRates = totals.ToDictionary(
            kv => kv.Key,
            kv => totalMisses > 0 ? (double)kv.Value / totalMisses : 0.0);

        return new MissPatternProfile
        {
            TotalMisses      = totalMisses,
            MissesByPattern  = totals,
            MissRateByPattern = missRates,
            ReplayCount      = scoresWithReplay.Count,
        };
    }

    private static void FillLevels(SkillWindow window)
    {
        double max = window.Skills.Values.Max();
        double avg = window.Skills.Values.Average();

        window.PrimarySkill = window.Skills.MaxBy(kv => kv.Value).Key;

        // WeakestSkill: только скиллы с достаточной confidence
        var confidentSkills = window.Skills
            .Where(kv => window.Confidence.GetValueOrDefault(kv.Key) > 0.2)
            .ToList();

        window.WeakestSkill = confidentSkills.Count > 0
            ? confidentSkills.MinBy(kv => kv.Value).Key
            : null;

        foreach (var (name, value) in window.Skills)
        {
            window.Levels[name] = value >= max * 0.8 ? "Strong"
                                : value >= avg * 0.8 ? "Average"
                                : "Weak";
        }
    }

    private static double GetMapSkillValue(MapSkillVector map, string skill) =>
        skill switch
        {
            // osu!std
            "FlowAim"          => map.FlowAim,
            "WideAngleAim"     => map.WideAngleAim,
            "Precision"        => map.Precision,
            "AimStamina"       => map.AimStamina,
            "Speed"            => map.Speed,
            "TappingStamina"   => map.TappingStamina,
            "FingerControl"    => map.FingerControl,
            "DensityReading"   => map.DensityReading,
            "SliderControl"    => map.SliderControl,
            "Accuracy"         => map.Accuracy,
            // osu!mania
            "Stream"            => map.Stream,
            "Chordstream"       => map.Chordstream,
            "JackSpeed"         => map.JackSpeed,
            "Chordjack"         => map.Chordjack,
            "Stamina"           => map.Stamina,
            "Density"           => map.Density,
            "LnControl"         => map.LnControl,
            "Technical"         => map.Technical,
            "TrillCoordination" => map.TrillCoordination,
            "SvReading"         => map.SvReading,
            _                   => 0,
        };

    private static string GetPrimaryRuleset(List<ScoreSkillContribution> contributions)
    {
        if (contributions.Count == 0) return "unknown";

        return contributions
            .GroupBy(s => s.Ruleset)
            .OrderByDescending(g => g.Count())
            .First().Key;
    }
}
