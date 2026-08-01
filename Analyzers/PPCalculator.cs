using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Scoring;

namespace OsuLazerExporter.Analyzers;

/// <summary>
/// Считает PP скора через официальные DifficultyCalculator + PerformanceCalculator лазера.
/// ScoreInfo.PP из Realm всегда null для локальных скоров — считаем сами.
/// Работает с "сырым" ScoreInfo (не ExportScore), пока Statistics/Mods ещё в родных типах
/// (Dictionary&lt;HitResult,int&gt; / Mod[]), а не сериализованы в строки.
/// </summary>
public static class PPCalculator
{
    public static double? Calculate(ScoreInfo score, IWorkingBeatmap? working)
    {
        if (working == null)
            return null;

        try
        {
            return score.Ruleset.ShortName switch
            {
                "osu"   => CalculateOsu(score, working),
                "mania" => CalculateMania(score, working),
                _       => null
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[PPCalculator] Ошибка расчёта PP для {score.BeatmapInfo?.GetDisplayTitle()}: {ex.Message}");
            return null;
        }
    }

    private static double CalculateOsu(ScoreInfo score, IWorkingBeatmap working)
    {
        var ruleset   = new OsuRuleset();
        var diffAttrs = new OsuDifficultyCalculator(ruleset.RulesetInfo, working).Calculate(score.Mods);
        return new OsuPerformanceCalculator().Calculate(score, diffAttrs).Total;
    }

    private static double CalculateMania(ScoreInfo score, IWorkingBeatmap working)
    {
        var ruleset   = new ManiaRuleset();
        var diffAttrs = new ManiaDifficultyCalculator(ruleset.RulesetInfo, working).Calculate(score.Mods);
        return new ManiaPerformanceCalculator().Calculate(score, diffAttrs).Total;
    }
}
