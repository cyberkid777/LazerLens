using osu.Game.Beatmaps;
using OsuLazerExporter.Analyzers.Beatmap;
using OsuLazerExporter.Analyzers.Replay;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Skills;

/// <summary>
/// Диспетчер: загружает .osu, вызывает нужный калькулятор,
/// возвращает ScoreSkillContribution для последующей агрегации.
/// </summary>
public static class SkillProfiler
{
    /// <summary>
    /// Строит SkillProfile скора. Если <paramref name="useReplay"/> = true и у скора есть локальный
    /// .osr — дополнительно прогоняет headless-симуляцию геймплея и уточняет Performance/Skills
    /// её результатами. Симуляция занимает секунды на реплей — по умолчанию выключена,
    /// включается явно (например, флагом в консоли или отдельным действием в GUI).
    /// </summary>
    public static SkillProfile Profile(ExportScore score, bool useReplay = false)
    {
        var working = BeatmapParser.Load(score.Beatmap.Hash);

        var profile = working == null
            ? score.PlayedRuleset switch
            {
                "osu"   => OsuSkillCalculator.FallbackToMetadata(score),
                "mania" => ManiaSkillCalculator.FallbackToMetadata(score),
                _       => new SkillProfile { DataSource = "Unsupported" }
            }
            : score.PlayedRuleset switch
            {
                "osu"   => OsuSkillCalculator.Calculate(score, working),
                "mania" => ManiaSkillCalculator.Calculate(score, working),
                _       => new SkillProfile { DataSource = "Unsupported" }
            };

        if (useReplay && working != null && profile.MapSkills != null)
        {
            var refined = TryRefineWithReplay(score, working, profile);
            if (refined != null)
                profile = refined;
        }

        return profile;
    }

    /// <summary>
    /// Пытается уточнить готовый SkillProfile данными реплея: декодирует .osr, прогоняет headless
    /// симуляцию геймплея, строит ReplayAnalysis и пересобирает Skills с уточнённым PerformanceVector.
    /// Любая ошибка на любом шаге (нет реплея, не удалось распарсить, не завершилась симуляция) —
    /// не фатальна, просто возвращаем null и профиль остаётся таким, каким был без реплея.
    /// </summary>
    private static SkillProfile? TryRefineWithReplay(ExportScore score, IWorkingBeatmap working, SkillProfile baseProfile)
    {
        try
        {
            var decodedReplay = ReplayDecoder.TryDecode(score);
            if (decodedReplay == null)
                return null;

            var simulation = HeadlessReplayRunner.Simulate(decodedReplay, working);
            if (simulation == null)
                return null;

            ReplayAnalysis? replayAnalysis = score.PlayedRuleset switch
            {
                "mania" => ManiaReplayAnalyzer.Analyze(simulation),
                // Передаём CS чтобы нормализовать displacement по реальному радиусу объекта
                "osu"   => OsuReplayAnalyzer.Analyze(simulation, score.Beatmap.CS),
                _       => null
            };
            if (replayAnalysis == null)
                return null;

            var refinedPerf = PerformanceAnalyzer.Analyze(score, replayAnalysis);

            var rebuilt = score.PlayedRuleset switch
            {
                "osu"   => OsuSkillCalculator.BuildProfile(baseProfile.MapSkills!, refinedPerf, baseProfile.DataSource),
                "mania" => ManiaSkillCalculator.BuildProfile(baseProfile.MapSkills!, refinedPerf, baseProfile.DataSource),
                _       => null
            };

            if (rebuilt != null)
                rebuilt.Replay = replayAnalysis;

            return rebuilt;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[SkillProfiler] Ошибка анализа реплея для скора {score.Id}: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Оборачивает готовый SkillProfile в ScoreSkillContribution для агрегации.
    /// </summary>
    public static ScoreSkillContribution Contribute(ExportScore score, SkillProfile skillProfile)
    {
        return new ScoreSkillContribution
        {
            ScoreId            = score.Id,
            Date               = score.Date,
            Ruleset            = score.PlayedRuleset,
            MapTitle           = score.Beatmap.Title,
            Stars              = score.Beatmap.Stars,
            MapSkills          = skillProfile.MapSkills ?? new MapSkillVector(),
            Performance        = skillProfile.Performance ?? new PerformanceVector(),
            SkillContributions = skillProfile.Skills,
            // Пробрасываем паттерны миссов если реплей были проанализированы
            MissesByPattern    = skillProfile.Replay?.MissesByPattern
                                    is { Count: > 0 } mp ? mp : null,
        };
    }
}
