namespace OsuLazerExporter.Models;

/// <summary>
/// Агрегированный профиль игрока по всем скорам.
/// Mania и osu!std хранятся раздельно — у них разные скиллы
/// и смешивать их в одном радар-чарте не имеет смысла.
/// </summary>
public class PlayerProfile
{
    /// <summary>Дата генерации профиля</summary>
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Основной рулсет игрока (по количеству скоров)</summary>
    public string PrimaryRuleset { get; set; } = "";

    /// <summary>Общее количество скоров</summary>
    public int TotalScores { get; set; }

    /// <summary>Количество скоров по рулсету</summary>
    public Dictionary<string, int> ScoresByRuleset { get; set; } = new();

    // ── osu!mania ────────────────────────────────────────────────────────────

    public RulesetProfile Mania { get; set; } = new();

    // ── osu!standard ─────────────────────────────────────────────────────────

    public RulesetProfile Osu { get; set; } = new();
}

/// <summary>
/// Профиль по одному рулсету: разбивка на временные периоды.
/// </summary>
public class RulesetProfile
{
    public SkillWindow AllTime    { get; set; } = new();
    public SkillWindow Last7Days  { get; set; } = new();
    public SkillWindow Last30Days { get; set; } = new();
    public SkillWindow LastYear   { get; set; } = new();

    /// <summary>
    /// Помесячная динамика: какой скилл преобладал в каждый месяц игры.
    /// В отличие от окон выше — тут нет temporal decay (это снимок конкретного месяца, а не "текущего" состояния).
    /// Отсортировано по возрастанию месяца.
    /// </summary>
    public List<TimelineEntry> Timeline { get; set; } = new();
}

/// <summary>
/// Скиллсет-снимок за один календарный месяц — используется для графика "какой скилл рос когда".
/// </summary>
public class TimelineEntry
{
    /// <summary>Месяц в формате yyyy-MM</summary>
    public string Month { get; set; } = "";

    /// <summary>Средний скилл за месяц: skill → значение 0..1</summary>
    public Dictionary<string, double> Skills { get; set; } = new();

    /// <summary>Преобладающий скилл этого месяца</summary>
    public string? PrimarySkill { get; set; }

    /// <summary>Количество скоров в этом месяце</summary>
    public int ScoreCount { get; set; }
}

/// <summary>
/// Скиллсет за конкретный временной период одного рулсета.
/// </summary>
public class SkillWindow
{
    /// <summary>Средний скилл за период: skill → значение 0..1</summary>
    public Dictionary<string, double> Skills { get; set; } = new();

    /// <summary>
    /// Confidence по каждому скиллу.
    /// 0 = нет данных, 1 = очень уверенно (50+ скоров на картах с этим скиллом).
    /// </summary>
    public Dictionary<string, double> Confidence { get; set; } = new();

    /// <summary>Уровни: Strong / Average / Weak</summary>
    public Dictionary<string, string> Levels { get; set; } = new();

    /// <summary>Топ скилл за период</summary>
    public string? PrimarySkill { get; set; }

    /// <summary>Слабейший скилл (только с confidence > 0.2)</summary>
    public string? WeakestSkill { get; set; }

    /// <summary>Количество скоров в этом периоде</summary>
    public int ScoreCount { get; set; }

    /// <summary>
    /// Диагностика паттернов миссов (osu!std). Заполняется только если есть данные реплеев.
    /// Не влияет на значения скиллов — это пурая диагностика для GUI.
    /// </summary>
    public MissPatternProfile? MissPatterns { get; set; }
}

/// <summary>
/// Агрегированная диагностика паттернов миссов по всем скорам периода.
/// Используется только для отображения в GUI, не как штраф за скилл.
/// </summary>
public class MissPatternProfile
{
    /// <summary>Общее кол-во миссов в анализированных реплеях</summary>
    public int TotalMisses { get; set; }

    /// <summary>Кол-во миссов по паттерну: WideAngle / Flow / Neutral</summary>
    public Dictionary<string, int> MissesByPattern { get; set; } = new();

    /// <summary>Доля миссов по паттерну (0..1). Удобно для барчарта в GUI.</summary>
    public Dictionary<string, double> MissRateByPattern { get; set; } = new();

    /// <summary>Сколько реплеев дало данные для этой диагностики</summary>
    public int ReplayCount { get; set; }
}
