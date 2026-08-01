using OsuMetric.Core.Models;

namespace OsuMetric.Core.Interfaces;

/// <summary>
/// Резолвит путь к фону карты на диске. Чисто данные — декодирование в Bitmap/кеш текстур
/// это забота Desktop-слоя (Core не знает про Avalonia).
/// </summary>
public interface IBeatmapImageService
{
    /// <summary>Абсолютный путь к файлу фона на диске, null если фона нет или файл не найден</summary>
    string? ResolveBackgroundPath(CachedScore score);
}
