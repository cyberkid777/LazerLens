namespace OsuLazerExporter.Models;

/// <summary>
/// Вектор производительности игрока на конкретном скоре.
/// Отвечает на вопрос: "насколько хорошо игрок справился?"
/// Все значения 0..1.
/// </summary>
public class PerformanceVector
{
    /// <summary>Сырая точность (0..1)</summary>
    public double AccuracyScore { get; set; }

    /// <summary>Доля perfect среди всех хитов</summary>
    public double PerfectRate { get; set; }

    /// <summary>Доля great среди всех хитов</summary>
    public double GreatRate { get; set; }

    /// <summary>Набитый комбо / максимальный (0..1)</summary>
    public double ComboEfficiency { get; set; }

    /// <summary>Штраф за миссы: 1.0 = no miss, снижается за каждый miss</summary>
    public double MissPenalty { get; set; }

    /// <summary>Качество удержания LN (ignore_hit / total_ln_ticks)</summary>
    public double LnHoldQuality { get; set; }

    /// <summary>Итоговый общий множитель производительности (0..1)</summary>
    public double Overall { get; set; }

    /// <summary>Unstable Rate из реплея (сырое значение, чем меньше тем стабильнее). Null если реплея нет.</summary>
    public double? ReplayUnstableRate { get; set; }

    /// <summary>Стабильность прицеливания по реплею (osu!std), 0..1. Null если реплея нет.</summary>
    public double? ReplayAimConsistency { get; set; }

    /// <summary>
    /// Координация между пальцами (мания), 0..1.
    /// 1.0 = все пальцы одинаково точны, низкое = есть слабый палец.
    /// Null если реплея нет.
    /// </summary>
    public double? ColCoordinationScore { get; set; }
}
