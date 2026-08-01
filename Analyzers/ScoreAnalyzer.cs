using OsuLazerExporter.Analyzers.Skills;
using OsuLazerExporter.Models;


namespace OsuLazerExporter.Analyzers;


public static class ScoreAnalyzer
{

    public static ScoreAnalysis Analyze(
        ExportScore score,
        SkillProfile skillProfile)
    {

        int totalHits = score.TotalNotesHit;

        int miss    = GetStat(score, "miss");
        int perfect = GetStat(score, "perfect");
        int great   = GetStat(score, "great");



        return new ScoreAnalysis
        {
            ScoreId = score.Id,


            Accuracy = score.Accuracy,

            PP = score.PP,


            Misses = miss,


            ComboBreaks =
                GetStat(score, "combo_break"),

            MaxComboHit = score.MaxComboHit,

            MaxComboPossible = score.MaxComboPossible,

            ComboEfficiency = score.MaxComboPossible is > 0
                ? (double)score.MaxComboHit / score.MaxComboPossible.Value
                : null,



            MissRate =
                totalHits == 0
                ? 0
                :
                (double)miss / totalHits,



            PerfectRate =
                totalHits == 0
                ? 0
                :
                (double)perfect / totalHits,



            GreatRate =
                totalHits == 0
                ? 0
                :
                (double)great / totalHits,



            Ruleset =
                score.PlayedRuleset,


            Stars =
                score.Beatmap.Stars,


            BPM =
                score.Beatmap.BPM,


            CS =
                score.Beatmap.CS,


            AR =
                score.Beatmap.AR,


            OD =
                score.Beatmap.OD,


            HP =
                score.Beatmap.HP,



            SkillCategory = skillProfile.PrimarySkill ?? DetectSkill(score),

            Skills = skillProfile

        };

    }



    private static int GetStat(
        ExportScore score,
        string key)
    {

        return score.Statistics.TryGetValue(
            key,
            out var value)
            ? value
            : 0;

    }




    private static string DetectSkill(ExportScore score)
    {
        return score.PlayedRuleset switch
        {
            "mania" => DetectMania(score),
            "osu"   => DetectOsu(score),
            "taiko" => DetectTaiko(score),
            "fruits" => "Catch",
            _       => "Unknown"
        };
    }

    private static string DetectMania(ExportScore score)
    {
        double bpm     = score.Beatmap.BPM;
        double stars   = score.Beatmap.Stars;
        double acc     = score.Accuracy;
        int    keys    = score.Beatmap.KeyCount;

        // Высокий BPM + сложная карта -> Speed/Stamina
        if (bpm >= 220 && stars >= 4)
            return "Speed";

        // Много колонок (7-8k) -> Reading/Coordination
        if (keys >= 7 && stars >= 4)
            return "Reading";

        // Сложная карта с хорошей точностью -> Technical
        if (stars >= 5.5 && acc >= 0.96)
            return "Technical";

        // Сложная карта с плохой точностью -> Stamina (не справился)
        if (stars >= 5.5)
            return "Stamina";

        // Средняя сложность, высокая точность -> Accuracy
        if (acc >= 0.99)
            return "Accuracy";

        // BPM высокий, но карта полегче -> Speed
        if (bpm >= 200)
            return "Speed";

        return "Reading";
    }

    private static string DetectOsu(ExportScore score)
    {
        double ar    = score.Beatmap.AR;
        double od    = score.Beatmap.OD;
        double stars = score.Beatmap.Stars;
        double bpm   = score.Beatmap.BPM;
        double acc   = score.Accuracy;

        // Высокий AR + высокий BPM -> Aim/Speed
        if (ar >= 9.5 && bpm >= 200)
            return stars >= 6 ? "Aim & Speed" : "Speed";

        // Высокий AR -> Aim
        if (ar >= 9)
            return "Aim";

        // Высокий OD, точная игра -> Accuracy
        if (od >= 9 && acc >= 0.975)
            return "Precision";

        // Низкий AR (hidden-style) -> Reading
        if (ar <= 8 && stars >= 5)
            return "Reading";

        // Высокий BPM -> Speed
        if (bpm >= 220)
            return "Speed";

        return "General";
    }

    private static string DetectTaiko(ExportScore score)
    {
        double bpm   = score.Beatmap.BPM;
        double stars = score.Beatmap.Stars;

        if (bpm >= 250 && stars >= 6)
            return "Speed";

        if (stars >= 6)
            return "Technical";

        return "Stamina";
    }

}