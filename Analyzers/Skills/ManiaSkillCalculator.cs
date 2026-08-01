using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mania;
using OsuLazerExporter.Analyzers.Beatmap;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Skills;

/// <summary>
/// Оркестрирует анализ mania скора:
/// 1. ManiaBeatmapAnalyzer → MapSkillVector  (что требует карта)
/// 2. PerformanceAnalyzer  → PerformanceVector (как сыграл игрок)
/// 3. MapSkill × PerfMult  → SkillProfile.Skills (итог)
/// </summary>
public static class ManiaSkillCalculator
{
    public static SkillProfile Calculate(ExportScore score, IWorkingBeatmap working)
    {
        // ── Этап 1: анализ карты ─────────────────────────────────────────────
        IBeatmap beatmap;
        try
        {
            var ruleset = new ManiaRuleset();
            beatmap = working.GetPlayableBeatmap(ruleset.RulesetInfo);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ManiaSkillCalculator] Ошибка загрузки {score.Beatmap.Title}: {ex.Message}");
            return FallbackToMetadata(score);
        }

        int keyCount = score.Beatmap.KeyCount > 0 ? score.Beatmap.KeyCount : 4;
        var mapSkills = ManiaBeatmapAnalyzer.Analyze(beatmap, keyCount);

        mapSkills = ModAdjuster.Apply(mapSkills, score.Mods, "mania");

        // ── Этап 2: производительность игрока ────────────────────────────────
        var perf = PerformanceAnalyzer.Analyze(score);

        // ── Этап 3: MapSkill × PerformanceMultiplier ─────────────────────────
        return BuildProfile(mapSkills, perf, "BeatmapFile");
    }

    public static SkillProfile FallbackToMetadata(ExportScore score)
    {
        double bpm   = score.Beatmap.BPM;
        double stars = score.Beatmap.Stars;
        double len   = score.Beatmap.Length;
        double bpmN  = Math.Min(1.0, bpm / 280.0);
        double starN = Math.Min(1.0, stars / 8.0);

        int ignoreHit  = score.Statistics.GetValueOrDefault("ignore_hit", 0);
        int ignoreMiss = score.Statistics.GetValueOrDefault("ignore_miss", 0);
        double lnPresence = score.TotalNotesHit > 0
            ? Math.Min(1.0, (ignoreHit + ignoreMiss) / (double)score.TotalNotesHit)
            : 0;

        var mapSkills = new MapSkillVector
        {
            Stream            = bpmN,
            Chordstream       = starN * 0.6,
            JackSpeed         = bpmN * 0.8,
            Chordjack         = starN * 0.5,
            Stamina           = Math.Min(1.0, len / 300.0) * starN,
            Density           = starN,
            LnControl         = lnPresence,
            Technical         = starN * 0.4,
            TrillCoordination = bpmN * 0.5,
            SvReading         = 0,
            DataSource        = "Metadata",
        };

        mapSkills = ModAdjuster.Apply(mapSkills, score.Mods, "mania");

        var perf = PerformanceAnalyzer.Analyze(score);
        return BuildProfile(mapSkills, perf, "Metadata");
    }

    /// <summary>
    /// Собирает SkillProfile из уже готового MapSkillVector и PerformanceVector.
    /// Публичный — используется SkillProfiler для пересборки скиллов после уточнения
    /// PerformanceVector данными реплея (сам MapSkillVector пересчитывать не нужно).
    /// </summary>
    public static SkillProfile BuildProfile(MapSkillVector mapSkills, PerformanceVector perf, string source)
    {
        var skillDict = mapSkills.ToDict("mania");
        var contributions = new Dictionary<string, double>();

        foreach (var (skill, mapValue) in skillDict)
        {
            double perfMult = PerformanceAnalyzer.GetSkillMultiplier(skill, perf);
            contributions[skill] = Math.Clamp(mapValue * perfMult, 0.0, 1.0);
        }

        var profile = new SkillProfile
        {
            MapSkills   = mapSkills,
            Performance = perf,
            Skills      = contributions,
            DataSource  = source,
        };

        FillSummary(profile);
        return profile;
    }

    private static void FillSummary(SkillProfile profile)
    {
        if (profile.Skills.Count == 0) return;

        double max = profile.Skills.Values.Max();
        double avg = profile.Skills.Values.Average();

        profile.PrimarySkill = profile.Skills.MaxBy(kv => kv.Value).Key;

        // WeakestSkill: только скиллы которые карта реально требует (mapValue > 0.1)
        // чтобы SvReading = 0 на карте без SV не считался слабостью
        var meaningful = profile.Skills
            .Where(kv => profile.MapSkills != null &&
                         profile.MapSkills.ToDict("mania").GetValueOrDefault(kv.Key) > 0.1)
            .ToList();

        profile.WeakestSkill = meaningful.Count > 0
            ? meaningful.MinBy(kv => kv.Value).Key
            : profile.Skills.MinBy(kv => kv.Value).Key;

        foreach (var (name, value) in profile.Skills)
        {
            profile.SkillLevels[name] = value >= max * 0.8 ? "Strong"
                                      : value >= avg * 0.8 ? "Average"
                                      : "Weak";
        }
    }
}
