using osu.Game.Beatmaps;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Difficulty;
using OsuLazerExporter.Analyzers.Beatmap;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Skills;

/// <summary>
/// Оркестрирует анализ osu!std скора:
/// 1. OsuDifficultyCalculator → OsuDifficultyAttributes (официальный лазер)
/// 2. OsuBeatmapAnalyzer      → MapSkillVector
/// 3. PerformanceAnalyzer     → PerformanceVector
/// 4. MapSkill × PerfMult     → SkillProfile.Skills
/// </summary>
public static class OsuSkillCalculator
{
    public static SkillProfile Calculate(ExportScore score, IWorkingBeatmap working)
    {
        // ── Этап 1+2: difficulty attributes → MapSkillVector ─────────────────
        MapSkillVector mapSkills;
        try
        {
            var ruleset    = new OsuRuleset();
            var calculator = new OsuDifficultyCalculator(ruleset.RulesetInfo, working);
            var attrs      = (OsuDifficultyAttributes)calculator.Calculate();
            mapSkills = OsuBeatmapAnalyzer.Analyze(attrs, score.Beatmap.OD);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[OsuSkillCalculator] Ошибка difficulty {score.Beatmap.Title}: {ex.Message}");
            return FallbackToMetadata(score);
        }

        mapSkills = ModAdjuster.Apply(mapSkills, score.Mods, "osu");

        // ── Этап 3: производительность игрока ────────────────────────────────
        var perf = PerformanceAnalyzer.Analyze(score);

        return BuildProfile(mapSkills, perf, "BeatmapFile");
    }

    public static SkillProfile FallbackToMetadata(ExportScore score)
    {
        var mapSkills = OsuBeatmapAnalyzer.FromMetadata(
            score.Beatmap.Stars,
            score.Beatmap.AR,
            score.Beatmap.OD,
            score.Beatmap.BPM);

        mapSkills = ModAdjuster.Apply(mapSkills, score.Mods, "osu");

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
        var skillDict     = mapSkills.ToDict("osu");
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

        FillSummary(profile, "osu");
        return profile;
    }

    private static void FillSummary(SkillProfile profile, string ruleset)
    {
        if (profile.Skills.Count == 0) return;

        double max = profile.Skills.Values.Max();
        double avg = profile.Skills.Values.Average();

        profile.PrimarySkill = profile.Skills.MaxBy(kv => kv.Value).Key;

        // WeakestSkill: только скиллы которые карта реально требует
        var meaningful = profile.Skills
            .Where(kv => profile.MapSkills != null &&
                         profile.MapSkills.ToDict(ruleset).GetValueOrDefault(kv.Key) > 0.1)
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
