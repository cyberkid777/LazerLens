using osu.Game.Scoring;
using OsuLazerExporter.Analyzers;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Находит и декодирует .osr файл для скора, если он есть локально.
/// </summary>
public static class ReplayDecoder
{
    /// <summary>
    /// Возвращает декодированный Score (со списком ReplayFrame) или null,
    /// если реплея нет локально или его не удалось распарсить.
    /// </summary>
    public static Score? TryDecode(ExportScore score)
    {
        if (string.IsNullOrWhiteSpace(score.ReplayFileHash))
            return null;

        var path = OsuFileStore.GetFilePath(score.ReplayFileHash);
        if (path == null)
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            return new ExporterScoreDecoder(score.Beatmap.Md5Hash, score.Beatmap.Hash).Parse(stream);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ReplayDecoder] Не удалось декодировать реплей {score.ReplayFileHash[..8]}...: {ex.Message}");
            return null;
        }
    }
}
