using OsuMetric.Core.Models;

namespace OsuMetric.Core.Interfaces;

/// <summary>
/// Грузит scores.json/analysis.json один раз и держит результат в памяти.
/// Поиск/фильтрация/сортировка (LibraryViewModel) работают поверх Scores и никогда
/// не должны вызывать LoadAsync повторно — см. Docs/DATA_FLOW.md "Search Flow".
/// </summary>
public interface IScoreService
{
    IReadOnlyList<CachedScore> Scores { get; }

    bool IsLoaded { get; }

    /// <summary>Сообщение последней ошибки загрузки, null если загрузка прошла успешно</summary>
    string? LoadError { get; }

    /// <summary>Срабатывает после каждого успешного LoadAsync — открытые страницы обновляют себя сами</summary>
    event Action? ScoresReloaded;

    Task LoadAsync(CancellationToken cancellationToken = default);
}
