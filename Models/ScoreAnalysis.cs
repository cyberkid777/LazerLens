namespace OsuLazerExporter.Models;

public class ScoreAnalysis
{
    public Guid ScoreId { get; set; }


    // Общие показатели

    public double Accuracy { get; set; }

    public double? PP { get; set; }


    public double MissRate { get; set; }

    public double PerfectRate { get; set; }

    public double GreatRate { get; set; }


    // Ошибки

    public int Misses { get; set; }

    public int ComboBreaks { get; set; }

    // Комбо

    /// <summary>Максимальный набитый комбо</summary>
    public int MaxComboHit { get; set; }

    /// <summary>Максимально возможный комбо на карте</summary>
    public int? MaxComboPossible { get; set; }

    /// <summary>Доля набитого комбо от максимального (0..1), null если MaxComboPossible неизвестен</summary>
    public double? ComboEfficiency { get; set; }


    // Карта

    public string Ruleset { get; set; } = "";

    public double Stars { get; set; }

    public double BPM { get; set; }

    public double CS { get; set; }

    public double AR { get; set; }

    public double OD { get; set; }

    public double HP { get; set; }


    // Анализ навыков

    public string SkillCategory { get; set; } = "";

    /// <summary>Детальный скиллсет-профиль с числами 0..1 по каждому навыку</summary>
    public SkillProfile? Skills { get; set; }
}