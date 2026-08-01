namespace OsuLazerExporter.Models;

/// <summary>
/// Вклад одного скора в профиль игрока.
/// MapSkill[skill] × Performance = ScoreSkillContribution[skill]
/// </summary>
public class ScoreSkillContribution
{
    public Guid ScoreId   { get; set; }
    public DateTimeOffset Date { get; set; }
    public string Ruleset { get; set; } = "";
    public string MapTitle { get; set; } = "";
    public double Stars    { get; set; }

    /// <summary>Что требовала карта (независимо от игрока)</summary>
    public MapSkillVector MapSkills { get; set; } = new();

    /// <summary>Как хорошо сыграл игрок</summary>
    public PerformanceVector Performance { get; set; } = new();

    /// <summary>
    /// Итоговый вклад в каждый скилл: MapSkill × PerformanceMultiplier.
    /// Это и есть то что идёт в PlayerProfile.
    /// </summary>
    public Dictionary<string, double> SkillContributions { get; set; } = new();

    /// <summary>Временной вес для агрегации (новые скоры весят больше)</summary>
    public double TimeWeight { get; set; }

    /// <summary>Удобный доступ к MapSkills.ToDict с правильным рулсетом</summary>
    public Dictionary<string, double> MapSkillDict => MapSkills.ToDict(Ruleset);

    /// <summary>
    /// Паттерны миссов из реплея (osu!std). Null если реплей не было.
    /// Хранится здесь чтобы PlayerProfileBuilder мог агрегировать.
    /// </summary>
    public Dictionary<string, int>? MissesByPattern { get; set; }
}
