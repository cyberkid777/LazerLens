namespace OsuLazerExporter.Models;

/// <summary>
/// Уточнение PerformanceVector на основе headless-симуляции геймплея по .osr.
/// Заполняется только если у скора есть локальный реплей и симуляция прошла успешно.
/// </summary>
public class ReplayAnalysis
{
    public bool Available { get; set; }

    /// <summary>"None" | "Simulated"</summary>
    public string DataSource { get; set; } = "None";

    // ── Mania ─────────────────────────────────────────────────────────────
    /// <summary>Unstable Rate = stddev(hit offsets) * 10</summary>
    public double? UnstableRate { get; set; }

    /// <summary>Средний оффсет попаданий, мс. Отрицательный = игрок бьёт рано.</summary>
    public double? MeanHitOffsetMs { get; set; }

    public double? LnReleaseUnstableRate { get; set; }

    public double? LnReleaseMeanOffsetMs { get; set; }

    /// <summary>Точность (0..1) по каждой колонке</summary>
    public Dictionary<int, double> PerColumnAccuracy { get; set; } = new();

    /// <summary>
    /// Координация между колонками (0..1).
    /// 1.0 = все пальцы одинаково точны. Низкое значение = есть слабый палец.
    /// Считается как 1 - stddev(PerColumnAccuracy) / max_possible_stddev.
    /// </summary>
    public double? ColCoordinationScore { get; set; }

    // ── Osu!std ───────────────────────────────────────────────────────────
    /// <summary>Стабильность клика относительно центра объекта (0..1, выше = стабильнее)</summary>
    public double? AimConsistency { get; set; }

    public double? FlowAimAccuracy { get; set; }

    public double? WideAngleAimAccuracy { get; set; }

    /// <summary>Количество миссов по типу паттерна (WideAngle / Flow / Neutral)</summary>
    public Dictionary<string, int> MissesByPattern { get; set; } = new();
}
