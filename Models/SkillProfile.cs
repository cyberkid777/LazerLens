namespace OsuLazerExporter.Models;

/// <summary>
/// Скиллсет-профиль одного скора.
/// Содержит: что требовала карта, как сыграл игрок, итоговый вклад.
/// </summary>
public class SkillProfile
{
    /// <summary>Что требовала карта (независимо от игрока)</summary>
    public MapSkillVector? MapSkills { get; set; }

    /// <summary>Производительность игрока на этом скоре</summary>
    public PerformanceVector? Performance { get; set; }

    /// <summary>
    /// Итоговые скиллы: MapSkill[x] × PerformanceMultiplier[x].
    /// Это то что показывается на радар-чарте для одного скора.
    /// </summary>
    public Dictionary<string, double> Skills { get; set; } = new();

    /// <summary>Уровни по каждому скиллу: Strong / Average / Weak</summary>
    public Dictionary<string, string> SkillLevels { get; set; } = new();

    /// <summary>Основной скилл этого скора</summary>
    public string? PrimarySkill { get; set; }

    /// <summary>Слабейший скилл</summary>
    public string? WeakestSkill { get; set; }

    /// <summary>Источник данных карты: BeatmapFile или Metadata</summary>
    public string DataSource { get; set; } = "Metadata";

    /// <summary>Уточнение по .osr реплею, если он был доступен и симуляция прошла успешно</summary>
    public ReplayAnalysis? Replay { get; set; }
}
