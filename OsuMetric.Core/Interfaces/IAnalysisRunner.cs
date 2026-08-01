namespace OsuMetric.Core.Interfaces;

/// <summary>Прогресс массового пересчёта: этап + позиция в списке скоров</summary>
public record AnalysisProgress(string Stage, int Current, int Total);

/// <summary>
/// Запускает Engine (OsuLazerExporter.exe) как отдельный процесс для тяжёлых операций —
/// см. Docs: точечный анализ реплея использует HeadlessReplayRunner (полноценный
/// osu!framework host), который небезопасно грузить прямо в процессе Avalonia-приложения.
/// </summary>
public interface IAnalysisRunner
{
    /// <summary>
    /// Пересчитывает один скор с headless-симуляцией реплея (обновляет analysis.json на месте).
    /// stageProgress получает текстовые метки этапов ("Loading score data", "Simulating replay"...).
    /// </summary>
    Task<bool> AnalyzeReplayAsync(Guid scoreId, IProgress<string>? stageProgress = null, CancellationToken cancellationToken = default);

    /// <summary>Полный ре-экспорт: скан Realm → PP → skill-анализ → scores/analysis/player_profile.json</summary>
    Task<bool> ReanalyzeAllScoresAsync(IProgress<AnalysisProgress>? progress = null, CancellationToken cancellationToken = default);
}
