using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using OsuLazerExporter.Analyzers;

namespace OsuLazerExporter.Analyzers.Beatmap;

/// <summary>
/// Находит и загружает .osu файлы из локального хранилища лазера по хешу битмапа.
/// </summary>
public static class BeatmapParser
{
    // Кешируем загруженные битмапы чтобы не читать один файл по несколько раз
    // (игрок может иметь много скоров на одной карте)
    private static readonly Dictionary<string, IWorkingBeatmap?> Cache = new();

    /// <summary>
    /// Загружает IWorkingBeatmap по хешу файла.
    /// Возвращает null если файл не найден или не удалось распарсить.
    /// </summary>
    public static IWorkingBeatmap? Load(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
            return null;

        if (Cache.TryGetValue(hash, out var cached))
            return cached;

        var path = GetFilePath(hash);
        if (path == null)
        {
            Cache[hash] = null;
            return null;
        }

        try
        {
            // Регистрируем декодеры — без этого Decoder.GetDecoder не знает про .osu формат
            LegacyBeatmapDecoder.Register();

            var working = new FlatWorkingBeatmap(path);
            Cache[hash] = working;
            return working;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[BeatmapParser] Не удалось загрузить {hash[..8]}...: {ex.Message}");
            Cache[hash] = null;
            return null;
        }
    }

    /// <summary>
    /// Строит путь к файлу по хешу. Возвращает null если файл не существует.
    /// </summary>
    public static string? GetFilePath(string hash) => OsuFileStore.GetFilePath(hash);

    /// <summary>
    /// Очищает кеш (полезно если много скоров и нужно освободить память).
    /// </summary>
    public static void ClearCache() => Cache.Clear();
}
