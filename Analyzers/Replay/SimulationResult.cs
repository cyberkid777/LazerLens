using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Scoring;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Результат headless-прогона реплея через реальный геймплейный пайплайн лазера.
/// </summary>
public class SimulationResult
{
    public IReadOnlyList<JudgementResult> Judgements { get; init; } = Array.Empty<JudgementResult>();

    public IReadOnlyList<HitEvent> HitEvents { get; init; } = Array.Empty<HitEvent>();
}
